// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using Content.IntegrationTests.Fixtures;
using Content.IntegrationTests.Fixtures.Attributes;
using Content.Server.Administration.Managers;
using Content.Server.Database;
using Content.Shared.Administration;
using Content.Shared.CCVar;
using Robust.Shared.Enums;
using Robust.Shared.Network;
using Robust.Shared.Player;

namespace Content.IntegrationTests.Tests._BW;

[TestFixture]
[TestOf(typeof(AdminManager))]
public sealed class ServerHostTest : GameTest
{
    [SidedDependency(Side.Server)] private IAdminManager _admin = default!;
    [SidedDependency(Side.Server)] private IServerDbManager _db = default!;

    /// <summary>
    ///     The host gets every flag even when suspended in the database, and nobody else gets anything.
    /// </summary>
    [Test]
    public async Task HostKeepsEveryFlag()
    {
        // Everybody in a test comes from this machine.
        await OverrideCVar(Side.Server, CCVars.ConsoleLoginLocal, false);
        await _db.AddAdminAsync(new Admin { UserId = AdminManager.ServerHost, Deadminned = true, Suspended = true, Flags = [] });

        try
        {
            ((Dictionary<string, NetUserId>) Server.DummyUsers)["host"] = AdminManager.ServerHost;
            var host = await Join("host");
            var other = await Join("other");

            Assert.That(_admin.GetAdminData(other, includeDeAdmin: true), Is.Null);
            Assert.That(_admin.GetAdminData(host)?.Flags, Is.EqualTo(AdminFlagsHelper.Everything));
            Assert.That(_admin.GetAdminData(host)!.HasFlag(AdminFlags.Host));

            // What the permissions window does after a change.
            await Server.WaitPost(() => _admin.ReloadAdmin(host));
            await RunTicksSync(5);
            Assert.That(_admin.GetAdminData(host)?.Flags, Is.EqualTo(AdminFlagsHelper.Everything));
        }
        finally
        {
            await _db.RemoveAdminAsync(AdminManager.ServerHost);
        }
    }

    private async Task<ICommonSession> Join(string name)
    {
        var session = await Server.AddDummySession(name);
        await PoolManager.WaitUntil(Server, () => session.Status == SessionStatus.InGame);
        await RunTicksSync(5);
        return session;
    }
}
