namespace Content.Trauma.Server._BW.Economy;

/// <summary>
/// Makes a station get wall ATMs in its corridors when it's loaded.
/// </summary>
[RegisterComponent, Access(typeof(StationAtmSystem))]
public sealed partial class StationAtmsComponent : Component
{
    [DataField(required: true)]
    public EntProtoId Atm;

    /// <summary>
    /// Areas that have walls for the ATMs.
    /// </summary>
    [DataField(required: true)]
    public HashSet<EntProtoId> Corridors = new();

    /// <summary>
    /// Other areas that everyone can walk through. ATMs are placed to be close to them too.
    /// </summary>
    [DataField]
    public HashSet<EntProtoId> PublicAreas = new();

    /// <summary>
    /// There is one ATM for this many public tiles, but no more than <see cref="MaxAtms"/>.
    /// </summary>
    [DataField]
    public int TilesPerAtm = 450;

    [DataField]
    public int MaxAtms = 6;

    /// <summary>
    /// Least distance between two ATMs.
    /// </summary>
    [DataField]
    public float Spacing = 12f;
}
