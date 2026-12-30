using Robust.Shared.Map;

namespace Content.Server._BW.NanoParty;

[RegisterComponent]
public sealed partial class NanoPartyContestantComponent : Component
{
    [ViewVariables]
    public int Number;
}

[RegisterComponent]
public sealed partial class NanoPartySpectatorComponent : Component;

[RegisterComponent]
public sealed partial class NanoPartyArenaComponent : Component
{
    [ViewVariables]
    public bool InPlay;

    [ViewVariables]
    public MapId MapId;

    [ViewVariables]
    public EntityUid Map;

    [ViewVariables]
    public EntityUid Grid;

    [ViewVariables]
    public EntityUid Camera;

    [ViewVariables]
    public Vector2i Size;

    [ViewVariables]
    public HashSet<Vector2i> Solid = [];

    [ViewVariables]
    public Dictionary<char, List<Vector2i>> Marks = [];

    [ViewVariables]
    public float? CameraX;

    public IReadOnlyList<Vector2i> GetMarks(char mark)
    {
        return Marks.TryGetValue(mark, out var tiles) ? tiles : [];
    }

    public EntityCoordinates At(Vector2i tile)
    {
        return new EntityCoordinates(Grid, tile.X + 0.5f, tile.Y + 0.5f);
    }

    public EntityCoordinates At(System.Numerics.Vector2 position)
    {
        return new EntityCoordinates(Grid, position);
    }
}
