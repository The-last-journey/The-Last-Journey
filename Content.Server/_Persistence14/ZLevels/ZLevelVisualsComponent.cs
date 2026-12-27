using Robust.Shared.GameObjects;
using Robust.Shared.Serialization.Manager.Attributes;
using Robust.Shared.ViewVariables;

namespace Content.Server.ZLevels;

/// <summary>
/// Component that manages visual effects for z-levels.
/// </summary>
[RegisterComponent]
public sealed partial class ZLevelVisualsComponent : Component
{
    /// <summary>
    /// Whether dimming effects are enabled for this z-level.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite)]
    [DataField("dimmingEnabled")]
    public bool DimmingEnabled { get; set; } = true;

    /// <summary>
    /// The dimming factor for this z-level.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite)]
    [DataField("dimmingFactor")]
    public float DimmingFactor { get; set; } = 0.3f;

    /// <summary>
    /// The base color for this z-level's visuals.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite)]
    [DataField("baseColor")]
    public Color BaseColor { get; set; } = Color.White;

    /// <summary>
    /// Whether this z-level should render with a special effect.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite)]
    [DataField("specialEffect")]
    public string SpecialEffect { get; set; } = "";

    /// <summary>
    /// The intensity of the special effect.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite)]
    [DataField("effectIntensity")]
    public float EffectIntensity { get; set; } = 1.0f;

    /// <summary>
    /// Whether this z-level should be rendered with a different brightness.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite)]
    [DataField("brightness")]
    public float Brightness { get; set; } = 1.0f;

    /// <summary>
    /// The z-level this component is associated with.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite)]
    [DataField("zLevel")]
    public int ZLevel { get; set; } = 0;
}