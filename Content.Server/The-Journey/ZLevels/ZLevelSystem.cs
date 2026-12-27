
using System;
using System.Linq;
using System.Numerics;
using Robust.Shared.Console;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Maths;
using Robust.Shared.Physics.Components;
using Robust.Shared.Physics.Systems;

namespace Content.Server.ZLevels;

public sealed class ZLevelSystem : EntitySystem
{
    [Dependency] private readonly SharedPhysicsSystem _physics = default!;
    [Dependency] private readonly SharedTransformSystem _transform = default!;

    private const float PositionDriftThresholdSq = 0.25f; // 0.5 meters
    private const double RotationDriftThresholdRad = 0.2;
    private const float VelocityEpsilonSq = 0.0001f;
    private const float AngularVelocityEpsilon = 0.0001f;

    private bool _syncingDecks;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ZLevelComponent, MoveEvent>(OnMasterDeckMove);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = AllEntityQuery<ZLevelComponent, MapGridComponent>();
        while (query.MoveNext(out var uid, out var comp, out _))
        {
            if (!comp.Active || comp.ZLevel != 0 || comp.MasterMap != uid)
                continue;

            SyncDecksToMaster(uid, snap: false);
        }
    }

    private void OnMasterDeckMove(EntityUid uid, ZLevelComponent component, ref MoveEvent args)
    {
        if (!component.Active ||
            component.ZLevel != 0 ||
            component.MasterMap != uid)
            return;

        SyncDecksToMaster(uid, snap: false);
    }

    /// <summary>
    /// Syncs all active non-master decks in a Z-level group to the master grid's velocity,
    /// snapping position and rotation only when requested or when drift exceeds a large threshold (e.g. teleport).
    /// </summary>
    public void SyncDecksToMaster(EntityUid masterGrid, bool snap = true)
    {
        if (_syncingDecks)
            return;

        if (!Exists(masterGrid) ||
            !TryComp<ZLevelComponent>(masterGrid, out var masterComp) ||
            !masterComp.Active ||
            masterComp.ZLevel != 0 ||
            masterComp.MasterMap != masterGrid)
            return;

        _syncingDecks = true;
        try
        {
            var (masterPos, masterRot) = _transform.GetWorldPositionRotation(masterGrid);
            TryComp<PhysicsComponent>(masterGrid, out var masterPhysics);

            var query = AllEntityQuery<ZLevelComponent, MapGridComponent>();

            while (query.MoveNext(out var uid, out var deck, out _))
            {
                if (uid == masterGrid ||
                    !deck.Active ||
                    deck.MasterMap != masterGrid ||
                    deck.ZLevel == 0)
                    continue;

                if (masterPhysics != null && TryComp<PhysicsComponent>(uid, out var followerPhysics))
                {
                    if ((followerPhysics.LinearVelocity - masterPhysics.LinearVelocity).LengthSquared() > VelocityEpsilonSq)
                        _physics.SetLinearVelocity(uid, masterPhysics.LinearVelocity, body: followerPhysics);

                    if (MathF.Abs(followerPhysics.AngularVelocity - masterPhysics.AngularVelocity) > AngularVelocityEpsilon)
                        _physics.SetAngularVelocity(uid, masterPhysics.AngularVelocity, body: followerPhysics);
                }

                if (snap)
                {
                    _transform.SetWorldPositionRotation(uid, masterPos, masterRot);
                    continue;
                }

                var (followerPos, followerRot) = _transform.GetWorldPositionRotation(uid);
                var posDriftSq = (followerPos - masterPos).LengthSquared();
                var rotDrift = Math.Abs(Angle.ShortestDistance(followerRot, masterRot).Theta);

                if (posDriftSq > PositionDriftThresholdSq || rotDrift > RotationDriftThresholdRad)
                    _transform.SetWorldPositionRotation(uid, masterPos, masterRot);
            }
        }
        finally
        {
            _syncingDecks = false;
        }
    }

    /// <summary>
    /// Registers a grid as a member of a Z-level group.
    /// The master grid must occupy Z 0.
    /// </summary>
    public bool RegisterDeck(
        EntityUid grid,
        EntityUid masterGrid,
        int level)
    {
        if (!CanRegisterDeck(grid, masterGrid, level))
            return false;

        var component = EnsureComp<ZLevelComponent>(grid);

        component.ZLevel = level;
        component.MasterMap = masterGrid;
        component.Active = true;

        if (grid != masterGrid)
            SyncDecksToMaster(masterGrid);

        return true;
    }

    /// <summary>
    /// Registers three grids as one Z-level group.
    /// Lower = -1, Middle = 0, Upper = +1.
    /// All validation happens before any components are modified.
    /// </summary>
    public bool RegisterDeckGroup(EntityUid lower, EntityUid middle, EntityUid upper)
    {
        // All three grids must be different.
        if (lower == middle || middle == upper || lower == upper)
            return false;

        // All three entities must exist and be map grids.
        if (!Exists(lower) || !Exists(middle) || !Exists(upper))
            return false;

        if (!HasComp<MapGridComponent>(lower) ||
            !HasComp<MapGridComponent>(middle) ||
            !HasComp<MapGridComponent>(upper))
            return false;

        // Validate existing registrations, if any.
        if (TryComp<ZLevelComponent>(middle, out var existingMiddle) &&
            existingMiddle.MasterMap != null &&
            (existingMiddle.MasterMap != middle || existingMiddle.ZLevel != 0))
            return false;

        if (TryComp<ZLevelComponent>(lower, out var existingLower) &&
            existingLower.MasterMap != null &&
            (existingLower.MasterMap != middle || existingLower.ZLevel != -1))
            return false;

        if (TryComp<ZLevelComponent>(upper, out var existingUpper) &&
            existingUpper.MasterMap != null &&
            (existingUpper.MasterMap != middle || existingUpper.ZLevel != 1))
            return false;

        // Ensure no other grids already occupy these levels.
        var occupiedLower = FindDeck(middle, -1);
        var occupiedMiddle = FindDeck(middle, 0);
        var occupiedUpper = FindDeck(middle, 1);

        if (occupiedLower != null && occupiedLower != lower)
            return false;

        if (occupiedMiddle != null && occupiedMiddle != middle)
            return false;

        if (occupiedUpper != null && occupiedUpper != upper)
            return false;

        // Register the middle deck as the master.
        var middleComponent = EnsureComp<ZLevelComponent>(middle);
        middleComponent.ZLevel = 0;
        middleComponent.MasterMap = middle;
        middleComponent.Active = true;

        // Register lower deck.
        var lowerComponent = EnsureComp<ZLevelComponent>(lower);
        lowerComponent.ZLevel = -1;
        lowerComponent.MasterMap = middle;
        lowerComponent.Active = true;

        // Register upper deck.
        var upperComponent = EnsureComp<ZLevelComponent>(upper);
        upperComponent.ZLevel = 1;
        upperComponent.MasterMap = middle;
        upperComponent.Active = true;

        SyncDecksToMaster(middle);

        return true;
    }

    /// <summary>
    /// Checks whether a grid can be registered without modifying it.
    /// </summary>
    private bool CanRegisterDeck(
        EntityUid grid,
        EntityUid masterGrid,
        int level)
    {
        if (!Exists(grid) ||
            !Exists(masterGrid))
            return false;

        if (!HasComp<MapGridComponent>(grid) ||
            !HasComp<MapGridComponent>(masterGrid))
            return false;

        if (grid == masterGrid && level != 0)
            return false;

        if (grid != masterGrid && level == 0)
            return false;

        // A non-master grid requires a valid registered master.
        if (grid != masterGrid)
        {
            if (!TryComp<ZLevelComponent>(
                    masterGrid,
                    out var masterComponent))
                return false;

            if (masterComponent.MasterMap != masterGrid ||
                masterComponent.ZLevel != 0 ||
                !masterComponent.Active)
                return false;
        }

        // Do not allow a grid to be moved between groups
        // by accidentally registering it again.
        if (TryComp<ZLevelComponent>(grid, out var existing))
        {
            if (existing.MasterMap != null &&
                existing.MasterMap != masterGrid)
                return false;

            // Do not silently change an existing registration.
            if (existing.MasterMap == masterGrid &&
                existing.ZLevel != level)
                return false;
        }

        // Ensure that another active grid does not occupy this level.
        var occupied = FindDeck(masterGrid, level);

        if (occupied != null && occupied != grid)
            return false;

        return true;
    }

    /// <summary>
    /// Removes Z-level registration from all grids belonging to a master grid.
    /// </summary>
    public int UnregisterDeckGroup(EntityUid masterGrid)
    {
        var toRemove = new List<EntityUid>();
        var query = AllEntityQuery<ZLevelComponent>();

        while (query.MoveNext(out var uid, out var component))
        {
            if (component.MasterMap == masterGrid)
                toRemove.Add(uid);
        }

        foreach (var uid in toRemove)
        {
            RemComp<ZLevelComponent>(uid);
        }

        return toRemove.Count;
    }

    /// <summary>
    /// Finds a grid within a particular Z-level group.
    /// </summary>
    public EntityUid? FindDeck(EntityUid masterGrid, int level)
    {
        var query = AllEntityQuery<ZLevelComponent, MapGridComponent>();

        while (query.MoveNext(out var uid, out var component, out _))
        {
            if (component.MasterMap != masterGrid)
                continue;

            if (component.ZLevel != level)
                continue;

            if (!component.Active)
                continue;

            return uid;
        }

        return null;
    }

    /// <summary>
    /// Gets the Z-level component belonging to an entity's current grid.
    /// </summary>
    public bool TryGetCurrentDeck(
    EntityUid uid,
    out EntityUid grid,
    out ZLevelComponent component)
    {
        grid = EntityUid.Invalid;
        component = default!;

        if (!TryComp(uid, out TransformComponent? xform))
            return false;

        if (xform.GridUid is not { } gridUid)
            return false;

        if (!TryComp<ZLevelComponent>(gridUid, out var deck))
            return false;

        if (!deck.Active || deck.MasterMap == null)
            return false;

        grid = gridUid;
        component = deck;

        return true;
    }

    /// <summary>
    /// Moves an entity one deck upward.
    /// </summary>
    public bool MoveEntityUp(EntityUid uid)
    {
        return MoveEntityRelative(uid, 1);
    }

    /// <summary>
    /// Moves an entity one deck downward.
    /// </summary>
    public bool MoveEntityDown(EntityUid uid)
    {
        return MoveEntityRelative(uid, -1);
    }

    /// <summary>
    /// Moves an entity relative to its current deck.
    /// </summary>
    public bool MoveEntityRelative(EntityUid uid, int offset)
    {
        if (!TryGetCurrentDeck(uid, out _, out var source))
            return false;

        return MoveEntityToLevel(uid, source.ZLevel + offset);
    }

    /// <summary>
    /// Moves an entity to another grid in the same Z-level group.
    /// Preserves its position relative to the deck.
    /// </summary>
    public bool MoveEntityToLevel(EntityUid uid, int targetLevel)
    {
        if (!TryGetCurrentDeck(uid, out var sourceGrid, out var source))
            return false;

        if (!source.Movable ||
            source.MasterMap is not { } masterGrid)
            return false;

        if (TryComp<ZLevelEntityComponent>(uid, out var entityComp) &&
            !entityComp.CanMoveBetweenZLevels)
            return false;

        var targetGrid = FindDeck(masterGrid, targetLevel);

        if (targetGrid == null)
            return false;

        if (targetGrid.Value == sourceGrid)
            return true;

        if (!TryComp<ZLevelComponent>(
                targetGrid.Value,
                out var target) ||
            !target.Movable)
            return false;

        var xform = Transform(uid);
        var localPosition = xform.Coordinates.Position;
        var worldRotation = xform.WorldRotation;

        _transform.SetCoordinates(
            uid,
            new EntityCoordinates(targetGrid.Value, localPosition));

        _transform.SetWorldRotation(uid, worldRotation);

        return true;
    }

    /// <summary>
    /// Moves an entity through a Z-level hole.
    /// </summary>
    public bool HandleEntityFalling(
        EntityUid uid,
        ZLevelHoleComponent hole)
    {
        if (!hole.Active || !hole.AllowFalling)
            return false;

        if (!TryComp<ZLevelEntityComponent>(uid, out var entityComponent))
            return false;

        if (!entityComponent.CanFallThroughHoles ||
            !entityComponent.CanMoveBetweenZLevels ||
            entityComponent.IsFalling)
            return false;

        if (!TryGetCurrentDeck(uid, out _, out var currentDeck))
            return false;

        if (currentDeck.ZLevel != hole.ZLevel ||
            hole.TargetZLevel == currentDeck.ZLevel)
            return false;

        entityComponent.IsFalling = true;

        try
        {
            return MoveEntityToLevel(uid, hole.TargetZLevel);
        }
        finally
        {
            entityComponent.IsFalling = false;
        }
    }

}
