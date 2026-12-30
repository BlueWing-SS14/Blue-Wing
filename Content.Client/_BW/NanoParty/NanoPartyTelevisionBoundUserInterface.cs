using Content.Shared._BW.NanoParty;
using Content.Shared.Ghost.Components;
using JetBrains.Annotations;
using Robust.Client.Player;
using Robust.Client.UserInterface;

namespace Content.Client._BW.NanoParty;

[UsedImplicitly]
public sealed partial class NanoPartyTelevisionBoundUserInterface(EntityUid owner, Enum uiKey) : BoundUserInterface(owner, uiKey)
{
    private NanoPartySystem? _party;
    private NanoPartyTelevisionWindow? _window;

    protected override void Open()
    {
        base.Open();

        _party = EntMan.System<NanoPartySystem>();
        _window = this.CreateWindow<NanoPartyTelevisionWindow>();
        _window.OnPower += on => SendMessage(new NanoPartyTelevisionPowerMessage(on));
        _window.OnChannel += channel => SendMessage(new NanoPartyTelevisionChannelMessage(channel));
        _window.OnVolume += volume => SendMessage(new NanoPartyTelevisionVolumeMessage(volume));
        _window.SetControllable(!EntMan.HasComponent<GhostComponent>(PlayerManager.LocalEntity));
        _party.OnShowChanged += Refresh;
        Refresh();
    }

    private void Refresh()
    {
        if (_window == null || _party == null || !EntMan.TryGetComponent<NanoPartyTelevisionComponent>(Owner, out var television))
            return;

        _window.SetTelevision(television, _party.GetShow());
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);

        if (disposing && _party != null)
            _party.OnShowChanged -= Refresh;
    }
}
