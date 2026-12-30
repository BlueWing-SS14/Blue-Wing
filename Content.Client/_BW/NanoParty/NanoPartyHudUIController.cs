using Content.Client.Gameplay;
using JetBrains.Annotations;
using Robust.Client.UserInterface.Controllers;
using Robust.Client.UserInterface;

namespace Content.Client._BW.NanoParty;

[UsedImplicitly]
public sealed partial class NanoPartyHudUIController : UIController, IOnStateEntered<GameplayState>, IOnStateExited<GameplayState>
{
    [UISystemDependency] private readonly NanoPartySystem? _party = default;

    private NanoPartyHud? _hud;

    public void OnStateEntered(GameplayState state)
    {
        if (_party == null)
            return;

        _hud = new NanoPartyHud(_party);
        UIManager.PopupRoot.AddChild(_hud);
        _party.OnShowChanged += Refresh;
        Refresh();
    }

    public void OnStateExited(GameplayState state)
    {
        if (_party != null)
            _party.OnShowChanged -= Refresh;

        _hud?.Orphan();
        _hud = null;
    }

    private void Refresh()
    {
        _hud?.Refresh();
    }
}
