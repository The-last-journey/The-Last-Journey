using Robust.Shared.GameObjects;

namespace Content.Server.ZLevels;

public sealed class ZLevelVisualsSystem : EntitySystem
{
    [Dependency] private readonly ZLevelSystem _zLevelSystem = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<ZLevelVisualsComponent, ComponentStartup>(OnVisualsStartup);
        SubscribeLocalEvent<ZLevelVisualsComponent, ComponentShutdown>(OnVisualsShutdown);
    }

    private void OnVisualsStartup(
        EntityUid uid,
        ZLevelVisualsComponent component,
        ComponentStartup args)
    {
        UpdateZLevelVisuals(uid, component);
    }

    private void OnVisualsShutdown(
        EntityUid uid,
        ZLevelVisualsComponent component,
        ComponentShutdown args)
    {
        // Clean up visual effects.
    }

    public void UpdateZLevelVisuals(
        EntityUid uid,
        ZLevelVisualsComponent component)
    {
        if (component.DimmingEnabled)
        {
            ApplyDimmingEffect(uid, component);
        }
    }

    private void ApplyDimmingEffect(
        EntityUid uid,
        ZLevelVisualsComponent component)
    {
        // Placeholder for client-side visual implementation.
    }

    public float GetDimmingFactor(int zLevel, int referenceZLevel)
    {
        var levelDifference = Math.Abs(zLevel - referenceZLevel);
        return Math.Max(0.0f, 1.0f - (levelDifference * 0.3f));
    }

    public bool ShouldDimEntity(EntityUid entity, int referenceZLevel)
    {
        var zLevel = GetEntityZLevel(entity);
        return zLevel > referenceZLevel;
    }

    private int GetEntityZLevel(EntityUid entity)
    {
        return _zLevelSystem.TryGetCurrentDeck(entity, out _, out var deck)
            ? deck.ZLevel
            : 0;
    }

    public void SetDimmingState(EntityUid uid, bool enabled)
    {
        if (!TryComp<ZLevelVisualsComponent>(uid, out var component))
            return;

        component.DimmingEnabled = enabled;

        UpdateZLevelVisuals(uid, component);
    }
}
