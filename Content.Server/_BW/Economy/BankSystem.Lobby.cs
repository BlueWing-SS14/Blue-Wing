using System.Threading.Tasks;
using Content.Server.GameTicking;
using Content.Shared._BW.Economy;
using Robust.Shared.Network;

namespace Content.Server._BW.Economy;

public sealed partial class BankSystem
{
    private void InitializeLobby()
    {
        SubscribeLocalEvent<PlayerJoinedLobbyEvent>(OnPlayerJoinedLobby);
    }

    private void OnPlayerJoinedLobby(PlayerJoinedLobbyEvent ev)
    {
        Track(SendCharacterBalances(ev.PlayerSession.UserId));
    }

    private async Task SendCharacterBalances(NetUserId userId)
    {
        var balances = await _db.GetCharacterBankBalances(userId);

        if (_player.TryGetSessionById(userId, out var session))
            RaiseNetworkEvent(new BankCharacterBalancesEvent(balances), session);
    }

    private async Task RefreshLobbyBalance(int accountId)
    {
        if (await _db.GetBankAccountOwner(accountId) is { } owner &&
            _player.TryGetSessionById(owner, out _) &&
            !_ticker.UserHasJoinedGame(owner))
        {
            await SendCharacterBalances(owner);
        }
    }
}
