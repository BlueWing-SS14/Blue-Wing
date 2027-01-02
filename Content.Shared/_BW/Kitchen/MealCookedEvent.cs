namespace Content.Shared._BW.Kitchen;

/// <summary>
/// Raised on a microwaved meal after it is spawned.
/// </summary>
[ByRefEvent]
public readonly record struct MealCookedEvent(MealMeat Meat);

[Flags]
public enum MealMeat : byte
{
    None = 0,
    Real = 1 << 0,
    Synthetic = 1 << 1,
}
