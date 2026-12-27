namespace Content.Server._Persistence14.ZLevels;

/// <summary>
/// On a map entity: the maps that hold the decks above and below grids on this map.
/// </summary>
[RegisterComponent]
public sealed partial class ZLevelMapComponent : Component
{
    [ViewVariables]
    public EntityUid? Above;

    [ViewVariables]
    public EntityUid? Below;
}

/// <summary>
/// On the main grid of a multi-deck ship.
/// </summary>
[RegisterComponent]
public sealed partial class ZShipComponent : Component
{
    [ViewVariables]
    public EntityUid Upper;

    [ViewVariables]
    public EntityUid Lower;
}

/// <summary>
/// On a deck grid that copies the movement of a main grid on another map.
/// </summary>
[RegisterComponent]
public sealed partial class ZFollowerComponent : Component
{
    [ViewVariables]
    public EntityUid Leader;

    /// <summary>
    /// +1 for the upper deck, -1 for the lower deck.
    /// </summary>
    [ViewVariables]
    public int Level;
}
