using System;
using System.Collections.Generic;
using Content.Server.Atmos.Components;
using Content.Server.Atmos.EntitySystems;
using Content.Shared.Atmos;
using Content.Shared.Atmos.Components;
using Content.Shared.Maps;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;

namespace Content.Server.ZLevels;

/// <summary>
/// Raised on a grid when <see cref="AtmosphereSystem"/> checks whether a missing tile
/// is covered by a deck below instead of being exposed to space.
/// </summary>
[ByRefEvent]
public record struct CheckZLevelFloorBelowEvent(Vector2i Indices, bool HasFloorBelow = false);

/// <summary>
/// System that handles atmospheric flow between adjacent Z-level decks
/// through missing tiles (open floors), ladders, and active Z-level holes.
/// </summary>
public sealed class ZLevelAtmosphereSystem : EntitySystem
{
    [Dependency] private readonly AtmosphereSystem _atmosphere = default!;
    [Dependency] private readonly ITileDefinitionManager _tileDefinitionManager = default!;
    [Dependency] private readonly SharedMapSystem _map = default!;
    [Dependency] private readonly ZLevelSystem _zLevel = default!;

    /// <summary>
    /// Interval in seconds between vertical atmospheric exchange passes.
    /// </summary>
    private const float AtmosFlowInterval = 0.25f;

    /// <summary>
    /// Fraction of gas exchanged per pass between vertically connected tiles.
    /// </summary>
    private const float VerticalFlowFraction = 0.25f;

    private float _accumulator;

    private readonly HashSet<Vector2i> _candidateCoords = new();
    private readonly List<(EntityUid Grid, ZLevelComponent Deck)> _groupDecks = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ZLevelAtmosphereComponent, ComponentStartup>(OnAtmosphereStartup);
        SubscribeLocalEvent<ZLevelAtmosphereComponent, ComponentShutdown>(OnAtmosphereShutdown);
        SubscribeLocalEvent<ZLevelComponent, CheckZLevelFloorBelowEvent>(OnCheckFloorBelow);
        SubscribeLocalEvent<TileChangedEvent>(OnTileChanged);
    }

    private void OnCheckFloorBelow(EntityUid uid, ZLevelComponent deck, ref CheckZLevelFloorBelowEvent args)
    {
        if (!CanDeckExchangeAtmosphere(uid, deck) || deck.MasterMap is not { } masterGrid)
            return;

        var lowerGrid = _zLevel.FindDeck(masterGrid, deck.ZLevel - 1);
        if (lowerGrid == null || !TryComp<MapGridComponent>(lowerGrid.Value, out var lowerGridComp))
            return;

        if (!_map.TryGetTileRef(lowerGrid.Value, lowerGridComp, args.Indices, out var tileRef) ||
            tileRef.Tile.IsEmpty)
            return;

        var tileDef = (ContentTileDefinition)_tileDefinitionManager[tileRef.Tile.TypeId];
        if (!tileDef.MapAtmosphere)
            args.HasFloorBelow = true;
    }

    private void OnTileChanged(ref TileChangedEvent ev)
    {
        if (!TryComp<ZLevelComponent>(ev.Entity, out var deck) ||
            !deck.Active ||
            deck.MasterMap is not { } masterGrid)
            return;

        var upperGrid = _zLevel.FindDeck(masterGrid, deck.ZLevel + 1);
        if (upperGrid != null)
        {
            foreach (var change in ev.Changes)
            {
                _atmosphere.InvalidateTile(upperGrid.Value, change.GridIndices);
            }
        }
    }

    private void OnAtmosphereStartup(
        EntityUid uid,
        ZLevelAtmosphereComponent component,
        ComponentStartup args)
    {
    }

    private void OnAtmosphereShutdown(
        EntityUid uid,
        ZLevelAtmosphereComponent component,
        ComponentShutdown args)
    {
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        _accumulator += frameTime;
        if (_accumulator < AtmosFlowInterval)
            return;

        _accumulator -= AtmosFlowInterval;
        ProcessVerticalFlow();
    }

    /// <summary>
    /// Runs one pass of vertical atmospheric exchange across all active Z-level groups.
    /// </summary>
    public void ProcessVerticalFlow()
    {
        var masterQuery = AllEntityQuery<ZLevelComponent, MapGridComponent>();
        while (masterQuery.MoveNext(out var masterUid, out var masterDeck, out _))
        {
            if (!masterDeck.Active || masterDeck.MasterMap != masterUid)
                continue;

            _groupDecks.Clear();
            var deckQuery = AllEntityQuery<ZLevelComponent, MapGridComponent>();
            while (deckQuery.MoveNext(out var deckUid, out var deckComp, out _))
            {
                if (!deckComp.Active || deckComp.MasterMap != masterUid)
                    continue;

                if (!CanDeckExchangeAtmosphere(deckUid, deckComp))
                    continue;

                _groupDecks.Add((deckUid, deckComp));
            }

            if (_groupDecks.Count < 2)
                continue;

            _groupDecks.Sort((a, b) => a.Deck.ZLevel.CompareTo(b.Deck.ZLevel));

            for (var i = 0; i < _groupDecks.Count - 1; i++)
            {
                var lower = _groupDecks[i];
                var upper = _groupDecks[i + 1];

                // Only exchange directly between adjacent Z-levels.
                if (upper.Deck.ZLevel - lower.Deck.ZLevel != 1)
                    continue;

                ExchangeBetweenDecks(lower.Grid, upper.Grid);
            }
        }
    }

    private bool CanDeckExchangeAtmosphere(EntityUid grid, ZLevelComponent deck)
    {
        if (!deck.Active || !deck.HasAtmosphere || deck.Sealed)
            return false;

        if (TryComp<ZLevelAtmosphereComponent>(grid, out var atmosComp) &&
            (!atmosComp.AtmosFlowEnabled || atmosComp.Sealed))
            return false;

        return true;
    }

    private void ExchangeBetweenDecks(EntityUid lowerGrid, EntityUid upperGrid)
    {
        if (!TryComp<MapGridComponent>(lowerGrid, out var lowerGridComp) ||
            !TryComp<MapGridComponent>(upperGrid, out var upperGridComp))
            return;

        TryComp<GridAtmosphereComponent>(lowerGrid, out var lowerAtmos);
        TryComp<GridAtmosphereComponent>(upperGrid, out var upperAtmos);

        if (lowerAtmos == null && upperAtmos == null)
            return;

        _candidateCoords.Clear();

        // 1. Missing tiles on the upper deck where the lower deck has mutable air.
        if (lowerAtmos != null)
        {
            foreach (var (coords, tile) in lowerAtmos.Tiles)
            {
                if (tile.Air is not { Immutable: false })
                    continue;

                if (IsTileMissing(upperGrid, upperGridComp, coords))
                    _candidateCoords.Add(coords);
            }
        }

        // 2. Ladders connecting the upper deck down to the lower deck.
        var ladderQuery = EntityQueryEnumerator<ZLevelLadderComponent, TransformComponent>();
        while (ladderQuery.MoveNext(out _, out var ladder, out var xform))
        {
            if (xform.GridUid == upperGrid && ladder.CanGoDown)
            {
                _candidateCoords.Add(_map.TileIndicesFor(upperGrid, upperGridComp, xform.Coordinates));
            }
        }

        // 4. Active Z-level holes on either deck.
        var holeQuery = EntityQueryEnumerator<ZLevelHoleComponent, TransformComponent>();
        while (holeQuery.MoveNext(out _, out var hole, out var xform))
        {
            if (!hole.Active)
                continue;

            if (xform.GridUid == upperGrid)
                _candidateCoords.Add(_map.TileIndicesFor(upperGrid, upperGridComp, xform.Coordinates));
            else if (xform.GridUid == lowerGrid)
                _candidateCoords.Add(_map.TileIndicesFor(lowerGrid, lowerGridComp, xform.Coordinates));
        }

        if (_candidateCoords.Count == 0)
            return;

        TryComp<GasTileOverlayComponent>(lowerGrid, out var lowerOverlay);
        TryComp<GasTileOverlayComponent>(upperGrid, out var upperOverlay);

        var lowerMapUid = Transform(lowerGrid).MapUid;
        var upperMapUid = Transform(upperGrid).MapUid;
        TryComp<MapAtmosphereComponent>(lowerMapUid, out var lowerMapAtmos);
        TryComp<MapAtmosphereComponent>(upperMapUid, out var upperMapAtmos);

        var lowerGridEnt = new Entity<GridAtmosphereComponent?, GasTileOverlayComponent?>(lowerGrid, lowerAtmos, lowerOverlay);
        var upperGridEnt = new Entity<GridAtmosphereComponent?, GasTileOverlayComponent?>(upperGrid, upperAtmos, upperOverlay);
        Entity<MapAtmosphereComponent?>? lowerMapEnt = lowerMapUid != null ? (lowerMapUid.Value, lowerMapAtmos) : null;
        Entity<MapAtmosphereComponent?>? upperMapEnt = upperMapUid != null ? (upperMapUid.Value, upperMapAtmos) : null;

        foreach (var coords in _candidateCoords)
        {
            MixVerticalTiles(
                lowerGridEnt,
                lowerMapEnt,
                upperGridEnt,
                upperMapEnt,
                coords);
        }
    }

    private bool IsTileMissing(EntityUid grid, MapGridComponent gridComp, Vector2i coords)
    {
        return !_map.TryGetTileRef(grid, gridComp, coords, out var tileRef) || tileRef.Tile.IsEmpty;
    }

    private void MixVerticalTiles(
        Entity<GridAtmosphereComponent?, GasTileOverlayComponent?> lowerGridEnt,
        Entity<MapAtmosphereComponent?>? lowerMapEnt,
        Entity<GridAtmosphereComponent?, GasTileOverlayComponent?> upperGridEnt,
        Entity<MapAtmosphereComponent?>? upperMapEnt,
        Vector2i coords)
    {
        var lowerAir = _atmosphere.GetTileMixture(lowerGridEnt, lowerMapEnt, coords, excite: false);
        var upperAir = _atmosphere.GetTileMixture(upperGridEnt, upperMapEnt, coords, excite: false);

        if (lowerAir == null || upperAir == null)
            return;

        if (lowerAir.Immutable && upperAir.Immutable)
            return;

        if (!lowerAir.Immutable && !upperAir.Immutable)
        {
            if (_atmosphere.CompareExchange(lowerAir, upperAir) == AtmosphereSystem.GasCompareResult.NoExchange)
                return;

            var fromLower = lowerAir.RemoveRatio(VerticalFlowFraction);
            var fromUpper = upperAir.RemoveRatio(VerticalFlowFraction);

            _atmosphere.Merge(lowerAir, fromUpper);
            _atmosphere.Merge(upperAir, fromLower);

            _atmosphere.GetTileMixture(lowerGridEnt, lowerMapEnt, coords, excite: true);
            _atmosphere.GetTileMixture(upperGridEnt, upperMapEnt, coords, excite: true);
            return;
        }

        // One side is immutable (e.g. space vacuum or a map atmosphere).
        var mutableIsLower = !lowerAir.Immutable;
        var mutableAir = mutableIsLower ? lowerAir : upperAir;
        var immutableAir = mutableIsLower ? upperAir : lowerAir;

        if (immutableAir.TotalMoles <= Atmospherics.GasMinMoles)
        {
            if (mutableAir.TotalMoles <= Atmospherics.GasMinMoles)
                return;

            mutableAir.RemoveRatio(VerticalFlowFraction);
        }
        else
        {
            if (_atmosphere.CompareExchange(mutableAir, immutableAir) == AtmosphereSystem.GasCompareResult.NoExchange)
                return;

            mutableAir.RemoveRatio(VerticalFlowFraction);
            var fromImmutable = immutableAir.RemoveRatio(VerticalFlowFraction);
            _atmosphere.Merge(mutableAir, fromImmutable);
        }

        if (mutableIsLower)
            _atmosphere.GetTileMixture(lowerGridEnt, lowerMapEnt, coords, excite: true);
        else
            _atmosphere.GetTileMixture(upperGridEnt, upperMapEnt, coords, excite: true);
    }

    /// <summary>
    /// Checks if there's a connection between two z-levels.
    /// </summary>
    public bool HasAtmosphericConnection(int zLevel1, int zLevel2)
    {
        return Math.Abs(zLevel1 - zLevel2) <= 1;
    }

    /// <summary>
    /// Gets the atmospheric pressure difference between two z-levels.
    /// </summary>
    public float GetPressureDifference(int zLevel1, int zLevel2)
    {
        return (zLevel1 - zLevel2) * 0.1f;
    }

    /// <summary>
    /// Handles an entity moving between z-levels.
    /// </summary>
    public void HandleAtmosphericTransition(
        EntityUid entity,
        int fromZLevel,
        int toZLevel)
    {
        var pressureDiff = GetPressureDifference(fromZLevel, toZLevel);

        ApplyPressureEffects(entity, pressureDiff);
    }

    /// <summary>
    /// Applies pressure effects to an entity.
    /// </summary>
    private void ApplyPressureEffects(EntityUid entity, float pressureDiff)
    {
        // Pressure effects implementation goes here.
    }

    /// <summary>
    /// Sets atmospheric flow state for a z-level.
    /// </summary>
    public void SetAtmosFlowState(EntityUid uid, bool enabled)
    {
        if (TryComp<ZLevelAtmosphereComponent>(uid, out var component))
        {
            component.AtmosFlowEnabled = enabled;
        }
    }
}
