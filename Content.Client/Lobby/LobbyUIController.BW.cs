using Content.Client._BW.Economy;
using Content.Client.Lobby.UI;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controllers;

namespace Content.Client.Lobby;

public sealed partial class LobbyUIController : IOnSystemChanged<BankSystem>
{
    [UISystemDependency] private readonly BankSystem _bank = default!;

    public void OnSystemLoaded(BankSystem system)
    {
        system.CharacterBalancesUpdated += OnCharacterBalancesUpdated;
    }

    public void OnSystemUnloaded(BankSystem system)
    {
        system.CharacterBalancesUpdated -= OnCharacterBalancesUpdated;
    }

    private void OnCharacterBalancesUpdated()
    {
        RefreshLobbyBalance();
        _characterSetup?.ReloadCharacterPickers();
    }

    private void RefreshLobbyBalance()
    {
        PreviewPanel?.SetBalance(GetBalanceText(_preferencesManager.Preferences?.SelectedCharacterIndex));
    }

    private void ShowBalance(CharacterPickerButton button, int slot)
    {
        button.SetBalance(GetBalanceText(slot));
    }

    private string? GetBalanceText(int? slot)
    {
        return slot is { } index && _bank.GetCharacterBalance(index) is { } balance
            ? Loc.GetString("bank-lobby-balance", ("amount", _bank.FormatCredits(balance)))
            : null;
    }
}
