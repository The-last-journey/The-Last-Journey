using Content.Shared.Interaction;
using Content.Shared.Verbs;
using Robust.Shared.GameObjects;
using Robust.Shared.Localization;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;

namespace Content.Server.ZLevels;

/// <summary>
/// Handles climbing interactions and context verbs for <see cref="ZLevelLadderComponent"/>.
/// </summary>
public sealed class ZLevelLadderSystem : EntitySystem
{
    [Dependency] private readonly SharedMapSystem _map = default!;
    [Dependency] private readonly ZLevelSystem _zLevel = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ZLevelLadderComponent, InteractHandEvent>(OnInteractHand);
        SubscribeLocalEvent<ZLevelLadderComponent, GetVerbsEvent<InteractionVerb>>(OnGetVerbs);
    }

    private void OnInteractHand(EntityUid uid, ZLevelLadderComponent component, InteractHandEvent args)
    {
        if (args.Handled)
            return;

        if (component.CanGoUp && !component.CanGoDown)
        {
            args.Handled = TryClimb(uid, args.User, 1, component);
            return;
        }

        if (component.CanGoDown && !component.CanGoUp)
        {
            args.Handled = TryClimb(uid, args.User, -1, component);
            return;
        }

        if (component.CanGoUp && component.CanGoDown)
        {
            if (TryClimb(uid, args.User, 1, component) || TryClimb(uid, args.User, -1, component))
                args.Handled = true;
        }
    }

    private void OnGetVerbs(EntityUid uid, ZLevelLadderComponent component, GetVerbsEvent<InteractionVerb> args)
    {
        if (!args.CanAccess || !args.CanInteract)
            return;

        if (CanClimb(uid, 1, component))
        {
            var user = args.User;
            args.Verbs.Add(new InteractionVerb
            {
                Text = Loc.GetString("zlevel-ladder-climb-up"),
                Act = () => TryClimb(uid, user, 1, component),
            });
        }

        if (CanClimb(uid, -1, component))
        {
            var user = args.User;
            args.Verbs.Add(new InteractionVerb
            {
                Text = Loc.GetString("zlevel-ladder-climb-down"),
                Act = () => TryClimb(uid, user, -1, component),
            });
        }
    }

    /// <summary>
    /// Checks whether <paramref name="ladder"/> can be climbed in direction <paramref name="delta"/>.
    /// Climbing up requires either a matching ladder (<see cref="ZLevelLadderComponent.CanGoDown"/>)
    /// or an open floor (empty tile or active <see cref="ZLevelHoleComponent"/>) at the destination tile.
    /// </summary>
    public bool CanClimb(
        EntityUid ladder,
        int delta,
        ZLevelLadderComponent? component = null)
    {
        if (!Resolve(ladder, ref component))
            return false;

        if (delta > 0 && !component.CanGoUp)
            return false;

        if (delta < 0 && !component.CanGoDown)
            return false;

        if (delta == 0)
            return false;

        if (!_zLevel.TryGetCurrentDeck(ladder, out _, out var currentDeck) ||
            currentDeck.MasterMap is not { } masterGrid)
            return false;

        var targetGrid = _zLevel.FindDeck(masterGrid, currentDeck.ZLevel + delta);
        if (targetGrid == null || !TryComp<MapGridComponent>(targetGrid.Value, out var targetGridComp))
            return false;

        if (delta < 0)
            return true;

        var targetCoords = new EntityCoordinates(targetGrid.Value, Transform(ladder).Coordinates.Position);
        var targetIndices = _map.TileIndicesFor(targetGrid.Value, targetGridComp, targetCoords);

        if (!_map.TryGetTileRef(targetGrid.Value, targetGridComp, targetIndices, out var tileRef) ||
            tileRef.Tile.IsEmpty)
            return true;

        foreach (var ent in _map.GetAnchoredEntities(targetGrid.Value, targetGridComp, targetIndices))
        {
            if (TryComp<ZLevelLadderComponent>(ent, out var targetLadder) && targetLadder.CanGoDown)
                return true;

            if (TryComp<ZLevelHoleComponent>(ent, out var hole) && hole.Active)
                return true;
        }

        return false;
    }

    /// <summary>
    /// Attempts to move <paramref name="user"/> up (+1) or down (-1) using the ladder.
    /// </summary>
    public bool TryClimb(
        EntityUid ladder,
        EntityUid user,
        int delta,
        ZLevelLadderComponent? component = null)
    {
        if (!CanClimb(ladder, delta, component))
            return false;

        return _zLevel.MoveEntityRelative(user, delta);
    }
}

