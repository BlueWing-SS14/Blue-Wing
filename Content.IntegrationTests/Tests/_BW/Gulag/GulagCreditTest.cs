using System.Collections.Immutable;
using System.Linq;
using System.Net;
using Content.IntegrationTests.Pair;
using Content.Server.Database;
using Content.Server.GameTicking;
using Content.Server.Materials;
using Content.Server.Power.Components;
using Content.Server._BW.Gulag;
using Content.Shared.Database;
using Content.Shared.GameTicking;
using Robust.Server.Player;
using Robust.Shared.GameObjects;
using Robust.Shared.Network;

namespace Content.IntegrationTests.Tests._BW.Gulag;

[TestFixture]
public sealed class GulagCreditTest
{
    private const double Hour = 3600;

    [Test]
    public async Task CreditIsAppliedOnce()
    {
        await using var pair = await PoolManager.GetServerClient();
        var db = pair.Server.ResolveDependency<IServerDbManager>();
        var user = new NetUserId(Guid.NewGuid());
        var (banId, expiration) = await AddBan(db, [user]);
        var id = Guid.NewGuid();

        Assert.That(await db.AddGulagCredit(id, banId, user, Hour), Is.True);
        Assert.That(await db.AddGulagCredit(id, banId, user, Hour), Is.True);
        Assert.That(await db.GetBansWithPendingGulagCredits(), Does.Contain(banId));

        var result = await db.ApplyGulagCredits(banId, true);
        Assert.That(result.Status, Is.EqualTo(GulagCreditStatus.Applied));
        Assert.That(result.Expiration, Is.EqualTo(expiration.AddHours(-1)));

        // Both the save and the apply get repeated after an error that hit once the data was committed.
        Assert.That(await db.AddGulagCredit(id, banId, user, Hour), Is.True);
        Assert.That((await db.ApplyGulagCredits(banId, true)).Status, Is.EqualTo(GulagCreditStatus.NothingApplied));
        Assert.That((await db.GetBanAsync(banId))!.ExpirationTime, Is.EqualTo(expiration.AddHours(-1)));
        Assert.That(await db.GetBansWithPendingGulagCredits(), Does.Not.Contain(banId));

        await db.AddUnbanAsync(new UnbanDef(banId, null, DateTimeOffset.UtcNow));
        Assert.That(await db.AddGulagCredit(Guid.NewGuid(), banId, user, Hour), Is.True);
        Assert.That((await db.ApplyGulagCredits(banId, true)).Status, Is.EqualTo(GulagCreditStatus.NothingApplied));
        Assert.That(await db.AddGulagCredit(Guid.NewGuid(), int.MaxValue, user, Hour), Is.False);

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task CreditRequiresListedUser()
    {
        await using var pair = await PoolManager.GetServerClient();
        var db = pair.Server.ResolveDependency<IServerDbManager>();
        var user = new NetUserId(Guid.NewGuid());
        var other = new NetUserId(Guid.NewGuid());

        Assert.Multiple(async () =>
        {
            Assert.That(await Apply([other], true), Is.False, "Someone else's ban");
            Assert.That(await Apply([], true), Is.False, "Ban without user IDs");
            Assert.That(await Apply([user, other], false), Is.False, "Shared ban, not allowed");
            Assert.That(await Apply([user, other], true), Is.True, "Shared ban, allowed");
            Assert.That(await Apply([user], false), Is.True, "Own ban");
        });

        await pair.CleanReturnAsync();
        return;

        async Task<bool> Apply(ImmutableArray<NetUserId> users, bool allowShared)
        {
            var (banId, expiration) = await AddBan(db, users);
            await db.AddGulagCredit(Guid.NewGuid(), banId, user, Hour);
            await db.ApplyGulagCredits(banId, allowShared);
            var changed = (await db.GetBanAsync(banId))!.ExpirationTime != expiration;
            await db.AddUnbanAsync(new UnbanDef(banId, null, DateTimeOffset.UtcNow));
            return changed;
        }
    }

    [Test]
    public async Task OreOnlyReducesOwnBan()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true, Dirty = true });
        AllowMissingMapError(pair);
        var server = pair.Server;
        var db = server.ResolveDependency<IServerDbManager>();
        var players = server.ResolveDependency<IPlayerManager>();
        var session = players.Sessions.Single();
        var gulag = server.System<GulagSystem>();
        var storage = server.System<MaterialStorageSystem>();
        var map = await pair.CreateTestMap();

        // The address ban lasts longer, but only the account ban may be reduced.
        var (ownBan, ownExpiration) = await AddBan(db, [session.UserId]);
        var (addressBan, addressExpiration) = await AddBan(db, [], session.Channel.RemoteEndPoint.Address, 48);

        EntityUid user = default;
        EntityUid processor = default;
        await server.WaitPost(() =>
        {
            user = server.EntMan.SpawnEntity("MobHuman", map.GridCoords);
            players.SetAttachedEntity(session, user);
            processor = server.EntMan.SpawnEntity("GulagOreProcessor", map.GridCoords);
            server.EntMan.GetComponent<ApcPowerReceiverComponent>(processor).NeedsPower = false;
            _ = gulag.HandleTemporaryBanAsync(session);
        });
        await pair.RunTicksSync(5);

        await server.WaitAssertion(() =>
        {
            Assert.That(gulag.IsUserGulagged(session.UserId, out var bans), Is.True);
            Assert.That(bans, Has.Count.EqualTo(2));
            Assert.That(storage.TryInsertMaterialEntity(user, server.EntMan.SpawnEntity("SteelOre1", map.GridCoords), processor), Is.True);
        });
        await pair.RunTicksSync(5);

        Assert.That((await db.GetBanAsync(ownBan))!.ExpirationTime, Is.LessThan(ownExpiration));
        Assert.That((await db.GetBanAsync(addressBan))!.ExpirationTime, Is.EqualTo(addressExpiration));

        await db.AddUnbanAsync(new UnbanDef(ownBan, null, DateTimeOffset.UtcNow));
        await server.WaitPost(() => _ = gulag.HandleTemporaryBanAsync(session));
        await pair.RunTicksSync(5);

        await server.WaitAssertion(() =>
        {
            Assert.That(gulag.IsUserGulagged(session.UserId), Is.True);
            Assert.That(storage.TryInsertMaterialEntity(user, server.EntMan.SpawnEntity("SteelOre1", map.GridCoords), processor), Is.False);
        });

        await db.AddUnbanAsync(new UnbanDef(addressBan, null, DateTimeOffset.UtcNow));
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task PendingCreditIsRecoveredAndSpawnIsBlockedWithoutMap()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings
        {
            Connected = true,
            DummyTicker = false,
            InLobby = true,
            Dirty = true,
        });
        AllowMissingMapError(pair);
        var server = pair.Server;
        var db = server.ResolveDependency<IServerDbManager>();
        var session = server.ResolveDependency<IPlayerManager>().Sessions.Single();
        var ticker = server.System<ServerGameTicker>();
        var gulag = server.System<GulagSystem>();

        var (banId, expiration) = await AddBan(db, [session.UserId]);
        await db.AddGulagCredit(Guid.NewGuid(), banId, session.UserId, Hour);

        await server.WaitPost(() => ticker.RestartRound());
        await pair.RunTicksSync(10);
        Assert.That((await db.GetBanAsync(banId))!.ExpirationTime, Is.EqualTo(expiration.AddHours(-1)));

        await server.WaitPost(() => _ = gulag.HandleTemporaryBanAsync(session));
        await pair.RunTicksSync(5);

        await server.WaitAssertion(() =>
        {
            Assert.That(gulag.IsUserGulagged(session.UserId), Is.True);
            Assert.That(gulag.IsGulagMapActive, Is.False);
            ticker.MakeJoinGame(session, EntityUid.Invalid);
            Assert.That(session.AttachedEntity, Is.Null);
            Assert.That(ticker.PlayerGameStatuses[session.UserId], Is.Not.EqualTo(PlayerGameStatus.JoinedGame));
        });

        await pair.RunTicksSync(10);
        Assert.That(server.ResolveDependency<IPlayerManager>().Sessions, Is.Empty);

        await db.AddUnbanAsync(new UnbanDef(banId, null, DateTimeOffset.UtcNow));
        await pair.CleanReturnAsync();
    }

    private static void AllowMissingMapError(TestPair pair)
    {
        pair.ServerLogHandler.JudgeLog += (sawmill, message) =>
            sawmill == "system.gulag" && message.RenderMessage().Contains("gulag map is not loaded");
    }

    private static async Task<(int Id, DateTimeOffset Expiration)> AddBan(
        IServerDbManager db,
        ImmutableArray<NetUserId> users,
        IPAddress address = null,
        int hours = 24)
    {
        var now = DateTimeOffset.UtcNow;
        var expiration = new DateTimeOffset(now.Ticks - now.Ticks % TimeSpan.TicksPerMicrosecond, now.Offset).AddHours(hours);
        ImmutableArray<(IPAddress address, int cidrMask)> addresses = [];
        if (address != null)
            addresses = [(address, address.GetAddressBytes().Length * 8)];
        else if (users.Length == 0)
            addresses = [(IPAddress.Parse("192.0.2.1"), 32)];

        var ban = await db.AddBanAsync(new BanDef(
            id: null,
            type: BanType.Server,
            userIds: users,
            addresses: addresses,
            hwIds: [],
            banTime: now,
            expirationTime: expiration,
            roundIds: [],
            playtimeAtNote: TimeSpan.Zero,
            reason: "test",
            severity: NoteSeverity.Medium,
            banningAdmin: null,
            unban: null));

        return (ban.Id!.Value, expiration);
    }
}
