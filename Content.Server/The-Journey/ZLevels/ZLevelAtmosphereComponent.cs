using Robust.Shared.GameObjects;
using Robust.Shared.Serialization.Manager.Attributes;
using Robust.Shared.ViewVariables;

namespace Content.Server.ZLevels;

/// <summary>
/// Component that manages atmospheric properties for a z-level.
/// </summary>
[RegisterComponent]
public sealed partial class ZLevelAtmosphereComponent : Component
{
    /// <summary>
    /// Whether atmospheric flow is enabled for this z-level.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite)]
    [DataField("atmosFlowEnabled")]
    public bool AtmosFlowEnabled { get; set; } = true;

    /// <summary>
    /// The base atmospheric pressure for this z-level.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite)]
    [DataField("pressure")]
    public float Pressure { get; set; } = 1.0f;

    /// <summary>
    /// The temperature of the atmosphere in this z-level.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite)]
    [DataField("temperature")]
    public float Temperature { get; set; } = 293.15f; // 20°C in Kelvin

    /// <summary>
    /// The atmospheric composition for this z-level.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite)]
    [DataField("composition")]
    public string Composition { get; set; } = "O2:78,N2:21,Ar:0.93,CO2:0.04";

    /// <summary>
    /// Whether this z-level has breathable atmosphere.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite)]
    [DataField("breathable")]
    public bool Breathable { get; set; } = true;

    /// <summary>
    /// The atmospheric density for this z-level.
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite)]
    [DataField("density")]
    public float Density { get; set; } = 1.0f;

    /// <summary>
    /// Whether this z-level has a seal (blocks atmospheric flow).
    /// </summary>
    [ViewVariables(VVAccess.ReadWrite)]
    [DataField("sealed")]
    public bool Sealed { get; set; } = false;
}