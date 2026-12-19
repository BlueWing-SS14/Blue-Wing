namespace Content.Server._BW.Gulag.Components;

/// <summary>
/// Marks a player entity that must remain on the gulag map.
/// </summary>
[RegisterComponent, Access(typeof(GulagSystem))]
public sealed partial class GulagBoundComponent : Component;
