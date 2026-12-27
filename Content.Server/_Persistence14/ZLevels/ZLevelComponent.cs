
using Robust.Shared.GameObjects;
using Robust.Shared.Serialization.Manager.Attributes;
using Robust.Shared.ViewVariables;

namespace Content.Server.ZLevels;

/// &lt;summary&gt;
/// Defines a map as a member of a Z-level group.
/// &lt;/summary&gt;
[RegisterComponent]
public sealed partial class ZLevelComponent : Component
{
    /// &lt;summary&gt;
    /// The vertical level of this map relative to the master map.
    /// &lt;/summary&gt;
    [ViewVariables(VVAccess.ReadWrite)]
    [DataField("zLevel")]
    public int ZLevel = 0;

    /// &lt;summary&gt;
    /// Whether this deck is currently active.
    /// &lt;/summary&gt;
    [ViewVariables(VVAccess.ReadWrite)]
    [DataField("active")]
    public bool Active = true;

    /// &lt;summary&gt;
    /// Whether entities can move between this deck and other decks.
    /// &lt;/summary&gt;
    [ViewVariables(VVAccess.ReadWrite)]
    [DataField("movable")]
    public bool Movable = true;

    /// &lt;summary&gt;
    /// Whether this deck has atmosphere.
    /// &lt;/summary&gt;
    [ViewVariables(VVAccess.ReadWrite)]
    [DataField("hasAtmosphere")]
    public bool HasAtmosphere = true;

    /// &lt;summary&gt;
    /// Whether this deck is sealed from adjacent decks.
    /// &lt;/summary&gt;
    [ViewVariables(VVAccess.ReadWrite)]
    [DataField("sealed")]
    public bool Sealed = false;

    [ViewVariables(VVAccess.ReadWrite)]
    [DataField("masterMap")]
    public EntityUid? MasterMap { get; set; } = null;
}
