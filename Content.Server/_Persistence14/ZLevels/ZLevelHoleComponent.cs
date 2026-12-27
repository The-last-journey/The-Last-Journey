using Content.Shared.Physics;
using Robust.Shared.GameObjects;
using Robust.Shared.Serialization.Manager.Attributes;
using Robust.Shared.ViewVariables;

namespace Content.Server.ZLevels;

/// <summary>
/// Component that defines holes in a z-level grid that allow entities to fall through.
/// </summary>
[RegisterComponent]
public sealed partial class ZLevelHoleComponent : Component
{
    /// <summary>
    /// The z-level this hole belongs to.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite)]
    [DataField("zLevel")]
    public int ZLevel { get; set; } = 0;

    /// <summary>
    /// The grid coordinates of this hole.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite)]
    [DataField("coordinates")]
    public Vector2i Coordinates { get; set; } = Vector2i.Zero;

    /// <summary>
    /// Whether this hole is active and allows entities to fall through.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite)]
    [DataField("active")]
    public bool Active { get; set; } = true;

    /// <summary>
    /// The target z-level this hole leads to.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite)]
    [DataField("targetZLevel")]
    public int TargetZLevel { get; set; } = 0;

    /// <summary>
    /// The target grid coordinates on the target z-level.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite)]
    [DataField("targetCoordinates")]
    public Vector2i TargetCoordinates { get; set; } = Vector2i.Zero;

    /// <summary>
    /// Whether entities should be able to fall through this hole.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite)]
    [DataField("allowFalling")]
    public bool AllowFalling { get; set; } = true;

    /// <summary>
    /// Whether entities should be able to move through this hole horizontally.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite)]
    [DataField("allowHorizontalMovement")]
    public bool AllowHorizontalMovement { get; set; } = true;
}