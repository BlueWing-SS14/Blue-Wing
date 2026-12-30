using Robust.Shared.GameStates;

namespace Content.Shared._BW.NanoParty;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class NanoPartyCameraComponent : Component
{
    [DataField, AutoNetworkedField]
    public float Zoom = 1;
}
