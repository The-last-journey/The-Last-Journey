
using Robust.Shared.GameObjects;

namespace Content.Server.ZLevels;

public sealed class ZLevelHoleSystem : EntitySystem
{
    [Dependency] private readonly ZLevelSystem _zLevelSystem = default!;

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
        if (!_zLevelSystem.TryGetCurrentDeck(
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

        _zLevelSystem.HandleEntityFalling(entity, hole);
    }
}
