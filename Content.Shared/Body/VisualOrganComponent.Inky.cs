namespace Content.Shared.Body;

public sealed partial class VisualOrganComponent
{
    [DataField, AutoNetworkedField]
    public Enum? SecondLayer;

    [DataField, AutoNetworkedField, AlwaysPushInheritance]
    public PrototypeLayerData? SecondData;
}
