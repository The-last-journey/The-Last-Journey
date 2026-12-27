using System.Collections.Generic;
using Content.Shared.Damage;
using Content.Shared.Damage.Systems;
using Content.Shared.Ghost.Components;
using Content.Shared.Mobs.Components;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;

namespace Content.Server.ZLevels;

public sealed class ZLevelHoleSystem : EntitySystem
{
    [Dependency] private readonly DamageableSystem _damageable = default!;
    [Dependency] private readonly SharedMapSystem _map = default!;
    [Dependency] private readonly ZLevelSystem _zLevel = default!;

    /// <summary>
    /// Blunt damage applied per deck fallen through an open floor hole.
    /// </summary>
    private const float FallDamagePerDeck = 20f;

    private readonly HashSet<EntityUid> _fallingEntities = new();

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<MobStateComponent, MoveEvent>(OnEntityMove);
        SubscribeLocalEvent<ZLevelEntityComponent, MoveEvent>(OnZLevelEntityMove);
    }

    private void OnEntityMove(EntityUid uid, MobStateComponent component, ref MoveEvent args)
    {
        TryFallThroughMissingTile(uid);
    }

    private void OnZLevelEntityMove(EntityUid uid, ZLevelEntityComponent component, ref MoveEvent args)
    {
        if (HasComp<MobStateComponent>(uid))
            return;

        TryFallThroughMissingTile(uid);
    }

    /// <summary>
    /// Checks if <paramref name="entity"/> is standing on a missing floor tile with a deck below it,
    /// moves it down, and applies fall damage.
    /// </summary>
    public bool TryFallThroughMissingTile(EntityUid entity)
    {
        if (!_fallingEntities.Add(entity))
            return false;

        try
        {
            if (HasComp<GhostComponent>(entity))
                return false;

            var xform = Transform(entity);
            if (xform.Anchored)
                return false;

            if (TryComp<ZLevelEntityComponent>(entity, out var zEnt) &&
                (!zEnt.CanFallThroughHoles || !zEnt.CanMoveBetweenZLevels || zEnt.IsFalling))
                return false;

            var decksFallen = 0;

            while (decksFallen < 10)
            {
                if (!_zLevel.TryGetCurrentDeck(entity, out var currentGrid, out var currentDeck) ||
                    currentDeck.MasterMap is not { } masterGrid ||
                    !TryComp<MapGridComponent>(currentGrid, out var currentGridComp))
                    break;

                if (_zLevel.FindDeck(masterGrid, currentDeck.ZLevel - 1) == null)
                    break;

                var tileIndices = _map.TileIndicesFor(currentGrid, currentGridComp, Transform(entity).Coordinates);
                if (_map.TryGetTileRef(currentGrid, currentGridComp, tileIndices, out var tileRef) &&
                    !tileRef.Tile.IsEmpty)
                    break;

                if (HasAnchoredLadder(currentGrid, currentGridComp, tileIndices))
                    break;

                if (!_zLevel.MoveEntityToLevel(entity, currentDeck.ZLevel - 1))
                    break;

                decksFallen++;
            }

            if (decksFallen == 0)
                return false;

            var damage = new DamageSpecifier
            {
                DamageDict = { { "Blunt", FallDamagePerDeck * decksFallen } }
            };
            _damageable.TryChangeDamage(entity, damage, ignoreResistances: false);

            return true;
        }
        finally
        {
            _fallingEntities.Remove(entity);
        }
    }

    private bool HasAnchoredLadder(EntityUid grid, MapGridComponent gridComp, Vector2i tileIndices)
    {
        foreach (var ent in _map.GetAnchoredEntities(grid, gridComp, tileIndices))
        {
            if (HasComp<ZLevelLadderComponent>(ent))
                return true;
        }

        return false;
    }

    /// <summary>
    /// Checks if an entity can fall through a hole.
    /// </summary>
    public bool CanFallThrough(
        EntityUid uid,
        ZLevelHoleComponent hole,
        EntityUid entity)
    {
        if (!hole.Active || !hole.AllowFalling)
            return false;

        if (!TryComp<ZLevelEntityComponent>(entity, out var component))
            return false;

        if (!component.CanFallThroughHoles ||
            !component.CanMoveBetweenZLevels ||
            component.IsFalling)
            return false;

        // Determine the entity's current level from its grid.
        if (!_zLevel.TryGetCurrentDeck(
                entity,
                out _,
                out var currentDeck))
            return false;

        if (currentDeck.ZLevel != hole.ZLevel)
            return false;

        if (hole.TargetZLevel == currentDeck.ZLevel)
            return false;

        // The entity and hole must be on the same map.
        var entityPos = Transform(entity).MapPosition;
        var holePos = Transform(uid).MapPosition;

        if (entityPos.MapId != holePos.MapId)
            return false;

        var distance =
            (entityPos.Position - holePos.Position).Length();

        return distance < 0.5f;
    }

    /// <summary>
    /// Handles an entity falling through a hole.
    /// </summary>
    public void HandleEntityFalling(
        EntityUid uid,
        ZLevelHoleComponent hole,
        EntityUid entity)
    {
        if (!CanFallThrough(uid, hole, entity))
            return;

        _zLevel.HandleEntityFalling(entity, hole);
    }
}
