using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Server._BW.Economy;
using Content.Server.Database;
using Content.Server.GameTicking;
using Robust.Server.Player;
using Robust.Shared.Network;
using ClientBankSystem = Content.Client._BW.Economy.BankSystem;

namespace Content.IntegrationTests.Tests._BW.Economy;

[TestFixture]
public sealed class BankLobbyTest : GameTest
{
    public override PoolSettings PoolSettings => new() { Connected = true, DummyTicker = false, InLobby = true, Dirty = true };

    private IServerDbManager Db => Server.ResolveDependency<IServerDbManager>();
    private ServerGameTicker Ticker => Server.System<ServerGameTicker>();
    private NetUserId User => Client.User!.Value;

    [Test]
    public async Task LobbyShowsOwnBalances()
    {
        var account = await GetAccount(User);
        Assert.That(GetShownBalance(0), Is.EqualTo(account.Balance));

        await Db.DepositToBankAccount(account.Id, 250);
        await Server.WaitPost(() => Ticker.RestartRound());
        await Pair.RunTicksSync(30);

        Assert.That(GetShownBalance(0), Is.EqualTo(account.Balance + 250));
        Assert.That(GetShownBalance(1), Is.Zero, "A character without an account has to show an empty balance");

        await Client.WaitPost(() => Client.System<ClientBankSystem>().ForgetCharacter(0));
        Assert.That(GetShownBalance(0), Is.Zero, "A deleted character left its balance to the next one");
    }

    [Test]
    public async Task TransferIsShownInLobby()
    {
        var target = await GetAccount(User);
        var sender = await Server.AddDummySession("BankSender");
        await Pair.RunTicksSync(10);

        await Server.WaitPost(() =>
        {
            Ticker.ToggleReady(sender, true);
            Ticker.StartRound();
        });
        await Pair.RunTicksSync(30);

        Assert.That(sender.AttachedEntity, Is.Not.Null);
        Assert.That(Ticker.UserHasJoinedGame(User), Is.False);

        var source = await GetAccount(sender.UserId);
        await Db.DepositToBankAccount(source.Id, 1000);
        await Server.WaitAssertion(() =>
        {
            Assert.That(Server.System<BankSystem>().TryTransfer(sender.AttachedEntity!.Value, target.Id, 300), Is.True);
        });
        await Pair.RunTicksSync(30);

        Assert.That(GetShownBalance(0), Is.EqualTo(target.Balance + 300));
    }

    private int? GetShownBalance(int slot)
    {
        return Client.System<ClientBankSystem>().GetCharacterBalance(slot);
    }

    private async Task<BankAccountRecord> GetAccount(NetUserId user)
    {
        var account = await Db.GetOrCreateBankAccount(user, 0);
        Assert.That(account, Is.Not.Null);
        return account!.Value;
    }
}
