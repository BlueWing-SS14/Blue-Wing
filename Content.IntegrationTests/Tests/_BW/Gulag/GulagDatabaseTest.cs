using System.Collections.Immutable;
using System.Linq;
using System.Net;
using Content.Server.Database;
using Content.Shared.Database;
using Robust.Server.Player;

namespace Content.IntegrationTests.Tests._BW.Gulag;

[TestFixture]
public sealed class GulagDatabaseTest
{
    [Test]
    public async Task SentenceExpirationUpdateRespectsConcurrencyTypeAndUnban()
    {
        await using var pair = await PoolManager.GetServerClient(new PoolSettings { Connected = true });
        var server = pair.Server;
        var db = server.ResolveDependency<IServerDbManager>();
        var playerManager = server.ResolveDependency<IPlayerManager>();
        var session = playerManager.Sessions.Single();
        var originalExpiration = DateTimeOffset.UtcNow.AddHours(1);
        var updatedExpiration = originalExpiration.AddHours(1);

        var serverBan = await db.AddBanAsync(new BanDef(
            id: null,
            type: BanType.Server,
            userIds: ImmutableArray.Create(session.UserId),
            addresses: ImmutableArray<(IPAddress address, int cidrMask)>.Empty,
            hwIds: ImmutableArray<ImmutableTypedHwid>.Empty,
            banTime: DateTimeOffset.UtcNow,
            expirationTime: originalExpiration,
            roundIds: ImmutableArray<int>.Empty,
            playtimeAtNote: TimeSpan.Zero,
            reason: "original reason",
            severity: NoteSeverity.Medium,
            banningAdmin: null,
            unban: null));

        var roleBan = await db.AddBanAsync(new BanDef(
            id: null,
            type: BanType.Role,
            userIds: ImmutableArray.Create(session.UserId),
            addresses: ImmutableArray<(IPAddress address, int cidrMask)>.Empty,
            hwIds: ImmutableArray<ImmutableTypedHwid>.Empty,
            banTime: DateTimeOffset.UtcNow,
            expirationTime: originalExpiration,
            roundIds: ImmutableArray<int>.Empty,
            playtimeAtNote: TimeSpan.Zero,
            reason: "role ban reason",
            severity: NoteSeverity.Medium,
            banningAdmin: null,
            unban: null,
            roles: ImmutableArray.Create(new BanRoleDef("Job", "Assistant"))));

        Assert.That(serverBan.Id, Is.Not.Null);
        Assert.That(roleBan.Id, Is.Not.Null);
        var serverBanId = serverBan.Id!.Value;
        var roleBanId = roleBan.Id!.Value;

        try
        {
            Assert.That(await db.TryEditServerBanExpiration(
                serverBanId,
                originalExpiration,
                updatedExpiration,
                editedBy: null,
                DateTimeOffset.UtcNow), Is.True);

            Assert.That(await db.TryEditServerBanExpiration(
                serverBanId,
                originalExpiration,
                updatedExpiration.AddHours(1),
                editedBy: null,
                DateTimeOffset.UtcNow), Is.False);

            Assert.That(await db.TryEditServerBanExpiration(
                roleBanId,
                originalExpiration,
                updatedExpiration,
                editedBy: null,
                DateTimeOffset.UtcNow), Is.False);

            var updatedBan = await db.GetBanAsync(serverBanId);
            var unchangedRoleBan = await db.GetBanAsync(roleBanId);
            var remarks = await db.GetAllAdminRemarks(session.UserId.UserId);
            var serverBanRemark = remarks.OfType<BanNoteRecord>().SingleOrDefault(r => r.Id == serverBanId);

            Assert.Multiple(() =>
            {
                Assert.That(updatedBan, Is.Not.Null);
                Assert.That(updatedBan!.ExpirationTime, Is.EqualTo(updatedExpiration));
                Assert.That(updatedBan.Reason, Is.EqualTo("original reason"));
                Assert.That(updatedBan.Severity, Is.EqualTo(NoteSeverity.Medium));
                Assert.That(serverBanRemark, Is.Not.Null);
                Assert.That(serverBanRemark!.LastEditedBy, Is.Null);
                Assert.That(unchangedRoleBan, Is.Not.Null);
                Assert.That(unchangedRoleBan!.ExpirationTime, Is.EqualTo(originalExpiration));
            });

            await db.AddUnbanAsync(new UnbanDef(serverBanId, null, DateTimeOffset.UtcNow));

            Assert.That(await db.TryEditServerBanExpiration(
                serverBanId,
                updatedExpiration,
                updatedExpiration.AddHours(1),
                editedBy: null,
                DateTimeOffset.UtcNow), Is.False);

            var unbannedServerBan = await db.GetBanAsync(serverBanId);
            Assert.That(unbannedServerBan?.ExpirationTime, Is.EqualTo(updatedExpiration));
        }
        finally
        {
            var currentServer = await db.GetBanAsync(serverBanId);
            if (currentServer?.Unban is null)
                await db.AddUnbanAsync(new UnbanDef(serverBanId, null, DateTimeOffset.UtcNow));

            var currentRole = await db.GetBanAsync(roleBanId);
            if (currentRole?.Unban is null)
                await db.AddUnbanAsync(new UnbanDef(roleBanId, null, DateTimeOffset.UtcNow));
        }

        await pair.CleanReturnAsync();
    }
}
