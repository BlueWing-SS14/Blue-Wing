using System.Linq;
using System.Numerics;
using Content.Goobstation.Shared.Weapons.SmartGun;
using Content.IntegrationTests.Pair;
using Content.Medical.Shared.Autodoc;
using Content.Server.Power.Components;
using Content.Shared.GameTicking;
using Content.Shared.Hands.EntitySystems;
using Content.Shared.Shuttles.BUIStates;
using Content.Shared.StatusEffectNew;
using Content.Trauma.Client.Radar;
using Content.Trauma.Common.Heretic;
using Content.Trauma.Server.Radar;
using Content.Trauma.Shared.Blink;
using Content.Trauma.Shared.Ghost;
using Content.Trauma.Shared.Heretic.Components.StatusEffects;
using Content.Trauma.Shared.Salvage.Components;
using Content.Trauma.Shared.Salvage.Systems;
using Robust.Server.Player;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Player;

namespace Content.IntegrationTests.Tests._BW;

/// <summary>
/// Sends requests a modified client could send and checks that the server ignores them.
/// </summary>
[TestFixture]
public sealed class ClientRequestValidationTest
{
    [Test]
    public async Task BlinkRequiresHeldItemAndFiniteDirection()
    {
        await using var pair = await GetPair();
        var (map, user, _) = await Setup(pair);
        var server = pair.Server;
        var xform = server.System<SharedTransformSystem>();

        EntityUid knife = default;
        await server.WaitPost(() => knife = server.EntMan.SpawnEntity("BetrayalKnife", map.GridCoords));
        await pair.RunTicksSync(5);
        var start = xform.GetWorldPosition(user);

        await Send(pair, new BlinkEvent(server.EntMan.GetNetEntity(knife), new Vector2(0, 3)));
        Assert.That(xform.GetWorldPosition(user), Is.EqualTo(start), "Blinked with an item on the floor");

        await server.WaitAssertion(() =>
            Assert.That(server.System<SharedHandsSystem>().TryPickupAnyHand(user, knife), Is.True));
        await pair.RunTicksSync(5);

        foreach (var bad in new[] { new Vector2(float.NaN, 1), new Vector2(float.PositiveInfinity, 0), new Vector2(float.MaxValue, 0) })
        {
            await Send(pair, new BlinkEvent(server.EntMan.GetNetEntity(knife), bad));
            Assert.That(xform.GetWorldPosition(user), Is.EqualTo(start), $"Blinked towards {bad}");
        }

        await Send(pair, new BlinkEvent(server.EntMan.GetNetEntity(knife), new Vector2(0, 3)));
        Assert.That(xform.GetWorldPosition(user), Is.Not.EqualTo(start), "Could not blink with a held item");

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task CarvingButtonOnlyWorksForOwnEntity()
    {
        await using var pair = await GetPair();
        var (map, user, session) = await Setup(pair);
        var server = pair.Server;
        var xform = server.System<SharedTransformSystem>();
        var status = server.System<StatusEffectsSystem>();
        var target = server.EntMan.GetNetCoordinates(map.GridCoords.Offset(new Vector2(0, 4)));

        EntityUid victim = default;
        await server.WaitAssertion(() =>
        {
            victim = server.EntMan.SpawnEntity("MobHuman", map.GridCoords);
            foreach (var mob in new[] { user, victim })
            {
                var carving = server.EntMan.SpawnEntity(null, map.GridCoords);
                Assert.That(status.TryUpdateStatusEffectDuration(mob, "CarvingAlertedStatusEffect", out var effect, TimeSpan.FromMinutes(1)), Is.True);
                server.EntMan.GetComponent<CarvingAlertedStatusEffectComponent>(effect!.Value).Locations[target] = carving;
            }
        });
        await pair.RunTicksSync(5);
        var victimStart = xform.GetWorldPosition(victim);
        var userStart = xform.GetWorldPosition(user);

        await Send(pair, new ButtonTagPressedEvent(CarvingAlertedStatusEffectComponent.Id, server.EntMan.GetNetEntity(victim), target));
        Assert.That(xform.GetWorldPosition(victim), Is.EqualTo(victimStart), "Teleported another player");
        Assert.That(xform.GetWorldPosition(user), Is.EqualTo(userStart));

        await Send(pair, new ButtonTagPressedEvent(CarvingAlertedStatusEffectComponent.Id, server.EntMan.GetNetEntity(user), target));
        Assert.That(xform.GetWorldPosition(user), Is.Not.EqualTo(userStart), "Could not teleport to own carving");

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task ClientCannotClearGhostCharacters()
    {
        await using var pair = await GetPair();
        var (_, _, session) = await Setup(pair);
        var characters = pair.Server.System<GhostCharacterSystem>();

        await pair.Server.WaitPost(() => characters.SetGhostRoleSlot(session.UserId, 3));
        await Send(pair, new RoundRestartCleanupEvent());
        Assert.That(characters.GetGhostRoleSlot(session.UserId), Is.EqualTo(3));

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task LaserPointerRequiresWielder()
    {
        await using var pair = await GetPair();
        var (map, user, _) = await Setup(pair);
        var server = pair.Server;

        EntityUid gun = default;
        await server.WaitPost(() => gun = server.EntMan.SpawnEntity("WeaponSubMachineSmart", map.GridCoords));
        await pair.RunTicksSync(5);
        var laser = server.EntMan.GetComponent<LaserPointerComponent>(gun);

        await Send(pair, new LaserPointerEntityHoveredEvent(null, Vector2.UnitX, server.EntMan.GetNetEntity(gun)));
        Assert.That(laser.LastNetworkEventTime, Is.EqualTo(TimeSpan.Zero), "Updated a pointer on the floor");

        // The client keeps sending updates by itself while holding it.
        await server.WaitAssertion(() =>
            Assert.That(server.System<SharedHandsSystem>().TryPickupAnyHand(user, gun), Is.True));
        await pair.RunTicksSync(10);
        Assert.That(laser.LastNetworkEventTime, Is.EqualTo(TimeSpan.Zero), "Updated an unwielded pointer");

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task RadarRequiresOpenUi()
    {
        await using var pair = await GetPair();
        var (map, user, _) = await Setup(pair);
        var server = pair.Server;
        var client = pair.Client;
        var ui = server.System<SharedUserInterfaceSystem>();
        var blips = client.System<RadarBlipsSystem>();

        EntityUid radar = default;
        await server.WaitPost(() =>
        {
            radar = server.EntMan.SpawnEntity("ComputerRadar", map.GridCoords);
            server.EntMan.GetComponent<ApcPowerReceiverComponent>(radar).NeedsPower = false;
            var blip = server.EntMan.SpawnEntity(null, map.GridCoords);
            server.EntMan.AddComponent<RadarBlipComponent>(blip).VisibleFromOtherGrids = true;
        });
        await pair.RunTicksSync(10);

        await Send(pair, new Content.Trauma.Shared.Radar.RequestBlipsEvent(server.EntMan.GetNetEntity(radar)));
        Assert.That(blips.GetRawBlips(), Is.Empty, "Got a report without looking at the radar");

        await server.WaitAssertion(() => Assert.That(ui.TryOpenUi(radar, RadarConsoleUiKey.Key, user), Is.True));
        await pair.RunTicksSync(5);
        await Send(pair, new Content.Trauma.Shared.Radar.RequestBlipsEvent(server.EntMan.GetNetEntity(radar)));
        Assert.That(blips.GetRawBlips(), Is.Not.Empty, "Got no report from an open radar");

        await server.WaitPost(() => ui.CloseUi(radar, RadarConsoleUiKey.Key));
        await pair.RunTicksSync(5);
        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task VoucherIsRedeemedOnce()
    {
        await using var pair = await GetPair();
        var (map, user, _) = await Setup(pair);
        var server = pair.Server;
        var vouchers = server.System<MiningVoucherSystem>();

        await server.WaitAssertion(() =>
        {
            var vendor = server.EntMan.SpawnEntity("VendingMachineSalvage", map.GridCoords);
            var voucher = server.EntMan.SpawnEntity("MiningVoucher", map.GridCoords);
            var vendorEnt = (vendor, server.EntMan.GetComponent<MiningVendorComponent>(vendor));
            var voucherEnt = (voucher, server.EntMan.GetComponent<MiningVoucherComponent>(voucher));

            var before = server.EntMan.EntityCount;
            vouchers.Redeem(vendorEnt, voucherEnt, 0, user);
            var after = server.EntMan.EntityCount;
            Assert.That(after, Is.GreaterThan(before));

            vouchers.Redeem(vendorEnt, voucherEnt, 0, user);
            Assert.That(server.EntMan.EntityCount, Is.EqualTo(after), "Redeemed the same voucher twice");
        });

        await pair.CleanReturnAsync();
    }

    [Test]
    public async Task AutodocRejectsInvalidIndices()
    {
        await using var pair = await GetPair();
        var (map, user, _) = await Setup(pair);
        var server = pair.Server;
        var autodoc = server.System<SharedAutodocSystem>();

        await server.WaitAssertion(() =>
        {
            var uid = server.EntMan.SpawnEntity("Autodoc", map.GridCoords);
            var ent = new Entity<AutodocComponent>(uid, server.EntMan.GetComponent<AutodocComponent>(uid));
            Assert.That(autodoc.CreateProgram(ent, "test"), Is.EqualTo(0));

            foreach (var index in new[] { int.MinValue, -1, 1, int.MaxValue })
            {
                Assert.That(autodoc.RemoveProgram(ent, index), Is.False);
                Assert.That(autodoc.AddStep(ent, index, null!, 0, user), Is.False);
                Assert.That(autodoc.RemoveStep(ent, index, 0), Is.False);
                Assert.That(autodoc.RemoveStep(ent, 0, index), Is.False);
                Assert.That(autodoc.StartProgram(ent, index, user), Is.False);
            }

            Assert.That(autodoc.IsActive(uid), Is.False);
            Assert.That(autodoc.RemoveProgram(ent, 0), Is.True);
        });

        await pair.CleanReturnAsync();
    }

    private static Task<TestPair> GetPair()
        => PoolManager.GetServerClient(new PoolSettings { Connected = true });

    private static async Task<(TestMapData Map, EntityUid User, ICommonSession Session)> Setup(TestPair pair)
    {
        var server = pair.Server;
        var players = server.ResolveDependency<IPlayerManager>();
        var session = players.Sessions.Single();
        var map = await pair.CreateTestMap();

        EntityUid user = default;
        await server.WaitPost(() =>
        {
            user = server.EntMan.SpawnEntity("MobHuman", map.GridCoords);
            players.SetAttachedEntity(session, user);
        });
        await pair.RunTicksSync(10);
        return (map, user, session);
    }

    private static async Task Send(TestPair pair, EntityEventArgs message)
    {
        await pair.Client.WaitPost(() => pair.Client.EntMan.EntityNetManager.SendSystemNetworkMessage(message));
        await pair.RunTicksSync(10);
    }
}
