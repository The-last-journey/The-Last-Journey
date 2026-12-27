using Robust.Shared.GameObjects;

namespace Content.Server.ZLevels;

public sealed class ZLevelMovementSystem : EntitySystem
{
    [Dependency] private readonly ZLevelSystem _zLevelSystem = default!;

    public bool CanMoveBetweenZLevels(
        EntityUid entity,
        int fromZLevel,
        int toZLevel)
    {
        if (!TryComp<ZLevelEntityComponent>(entity, out var component))
            return false;

        if (!component.CanMoveBetweenZLevels)
            return false;

        return Math.Abs((long)toZLevel - fromZLevel) <= 1;
    }

    public bool MoveEntityToZLevel(
        EntityUid entity,
        int targetZLevel)
    {
        return _zLevelSystem.MoveEntityToLevel(entity, targetZLevel);
    }

    public int GetEntityZLevel(EntityUid entity)
    {
        return _zLevelSystem.TryGetCurrentDeck(entity, out _, out var deck)
            ? deck.ZLevel
            : 0;
    }

    public bool IsInZLevelHole(EntityUid entity)
    {
        // TODO: Check the entity's position against active holes.
        return false;
    }

    public void HandleZLevelPhysics(
        EntityUid entity,
        int fromZLevel,
        int toZLevel)
    {
        // TODO: Implement physics interactions between z-levels.
    }
}
