using Content.Shared.Maps;
using Robust.Shared.Prototypes;

namespace Content.Shared._BW.NanoParty;

[RegisterComponent]
public sealed partial class NanoPartyTestComponent : Component
{
    [DataField(required: true)]
    public LocId Title;

    [DataField(required: true)]
    public LocId Tagline;

    [DataField(required: true)]
    public List<LocId> Rules = [];

    [DataField]
    public int Order;

    [DataField]
    public TimeSpan Duration = TimeSpan.FromSeconds(120);

    [DataField]
    public bool Race;

    [DataField]
    public Color Light = Color.FromHex("#8C9296");

    [DataField]
    public float Zoom = 1f;

    [DataField(required: true)]
    public List<string> Layout = [];

    [DataField]
    public string Solid = "#";

    [DataField]
    public Dictionary<string, ProtoId<ContentTileDefinition>> Tiles = [];

    [DataField]
    public Dictionary<string, EntProtoId> Entities = [];
}
