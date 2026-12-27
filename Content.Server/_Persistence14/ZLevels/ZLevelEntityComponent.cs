
using Robust.Shared.GameObjects;
using Robust.Shared.Serialization.Manager.Attributes;
using Robust.Shared.ViewVariables;

namespace Content.Server.ZLevels;

/// &lt;summary&gt;
/// Optional component controlling an entity's interaction
/// with Z-levels.
/// &lt;/summary&gt;
[RegisterComponent]
public sealed partial class ZLevelEntityComponent : Component
{
    /// &lt;summary&gt;
    /// Whether this entity can travel between decks.
    /// &lt;/summary&gt;
    [ViewVariables(VVAccess.ReadWrite)]
    [DataField("canMoveBetweenZLevels")]
    public bool CanMoveBetweenZLevels = true;

    /// &lt;summary&gt;
    /// Whether this entity can fall through openings.
    /// &lt;/summary&gt;
    [ViewVariables(VVAccess.ReadWrite)]
    [DataField("canFallThroughHoles")]
    public bool CanFallThroughHoles = true;

    /// &lt;summary&gt;
    /// Whether the entity is currently falling.
    /// &lt;/summary&gt;
    [ViewVariables(VVAccess.ReadWrite)]
    public bool IsFalling = false;
}
