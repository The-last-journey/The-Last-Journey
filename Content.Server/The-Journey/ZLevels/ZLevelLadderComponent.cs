using Robust.Shared.GameObjects;
using Robust.Shared.Serialization.Manager.Attributes;
using Robust.Shared.ViewVariables;

namespace Content.Server.ZLevels;

/// <summary>
/// Allows entities to climb up and/or down between linked Z-level decks.
/// </summary>
[RegisterComponent]
public sealed partial class ZLevelLadderComponent : Component
{
    [ViewVariables(VVAccess.ReadWrite)]
    [DataField("canGoUp")]
    public bool CanGoUp = true;

    [ViewVariables(VVAccess.ReadWrite)]
    [DataField("canGoDown")]
    public bool CanGoDown = true;
}

