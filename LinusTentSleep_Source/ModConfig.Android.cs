namespace LinusTentSleep;

/// <summary>Settings for the two independent tent features.</summary>
public sealed class ModConfig
{
    /// <summary>Allow the player to sleep on the bedroll inside Linus's tent.</summary>
    public bool AllowSleepingInLinusTent { get; set; } = true;

    /// <summary>Prevent the player's Tent Kit tent from disappearing overnight.</summary>
    public bool KeepPlayerTentOvernight { get; set; } = true;

    /// <summary>Left edge of the clickable bedroll area in Linus's Tent map coordinates.</summary>
    public int LinusBedMinX { get; set; } = 2;

    /// <summary>Right edge of the clickable bedroll area in Linus's Tent map coordinates.</summary>
    public int LinusBedMaxX { get; set; } = 3;

    /// <summary>Top edge of the clickable bedroll area in Linus's Tent map coordinates.</summary>
    public int LinusBedMinY { get; set; } = 2;

    /// <summary>Bottom edge of the clickable bedroll area in Linus's Tent map coordinates.</summary>
    public int LinusBedMaxY { get; set; } = 2;
}
