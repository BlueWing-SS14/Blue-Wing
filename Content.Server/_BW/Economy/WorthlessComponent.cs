namespace Content.Server._BW.Economy;

/// <summary>
/// Cargo pays nothing for this item, otherwise cheap food could be resold for a profit.
/// </summary>
[RegisterComponent]
public sealed partial class WorthlessComponent : Component;
