// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Collections.Generic;
using System.Linq;
using Content.IntegrationTests.Tests.Interaction;
using Content.Server.Communications;
using Content.Server.GameTicking;
using Content.Server.Power.Components;
using Content.Server.Power.EntitySystems;
using Content.Server.Station.Systems;
using Content.Server.StationEvents.Components;
using Content.Shared.Buckle;
using Content.Shared.Buckle.Components;
using Content.Shared.Doors.Components;
using Content.Shared.Doors.Systems;
using Content.Shared.EntityTable;
using Content.Shared.GameTicking.Components;
using Content.Shared.Maps;
using Content.Shared.Power;
using Content.Shared.Stunnable;
using Content.Shared.Throwing;
using Content.Trauma.Common.Radio;
using Content.Trauma.Server.Degradation;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;

namespace Content.IntegrationTests.Tests._Trauma;

[TestOf(typeof(AirlockFailureRule))]
#pragma warning disable RA0002 // the chance and charges are random otherwise
public sealed class DegradationTest : InteractionTest
{
    private static readonly EntProtoId Turbulence = "DegradationTurbulence";
    private static readonly ProtoId<EntityTablePrototype> EventsTable = "DegradationEventsTable";

    private const string StationId = "DegradationTestStation";

    protected override string PlayerPrototype => "MobHuman"; // has to count as crew

    [TestPrototypes]
    private const string Prototypes = $@"
- type: entity
  parent: [ BaseStation, BaseStationAllEventsEligible ]
  id: {StationId}
  components:
  - type: Transform

- type: gameMap
  id: {StationId}
  minPlayers: 0
  mapName: {StationId}
  mapPath: /Maps/Test/empty.yml
  stations:
    Station:
      mapNameTemplate: {StationId}
      stationProto: {StationId}
      components: []
";

    [SidedDependency(Side.Server)] private EntityTableSystem _table = default!;
    [SidedDependency(Side.Server)] private IPrototypeManager _proto = default!;
    [SidedDependency(Side.Server)] private ServerGameTicker _ticker = default!;
    [SidedDependency(Side.Server)] private ServerStationSystem _station = default!;
    [SidedDependency(Side.Server)] private SharedBuckleSystem _buckle = default!;
    [SidedDependency(Side.Server)] private SharedDoorSystem _door = default!;

    [Test]
    public async Task AirlocksJam()
    {
        await SetupStation();
        await StartRule("DegradationAirlocks");
        await Server.WaitPost(() =>
        {
            var failer = SEntMan.GetComponent<AirlockFailerComponent>(SPlayer);
            Assert.That(failer.Charges, Is.InRange(1, 5));
            failer.Charges = 1;
            failer.Chance = 1f;
        });

        var airlock = await Spawn("Airlock");
        await Server.WaitPost(() =>
        {
            SEntMan.GetComponent<ApcPowerReceiverComponent>(airlock).NeedsPower = false;
        });
        await RunTicks(5);
        await Server.WaitPost(() => _door.StartOpening(airlock, user: SPlayer));
        await RunSeconds(2);

        Assert.That(SEntMan.GetComponent<DoorBoltComponent>(airlock).BoltsDown, "The airlock must be bolted");
        Assert.That(SEntMan.GetComponent<DoorComponent>(airlock).State, Is.EqualTo(DoorState.Open), "The airlock must be stuck open");
        Assert.That(SEntMan.HasComponent<AirlockFailerComponent>(SPlayer), Is.False, "Charges must be used up");
    }

    [Test]
    public async Task AnnouncementsAreCorrupted()
    {
        await SetupStation();
        await StartRule("DegradationAnnouncements");

        var console = await Spawn("ComputerComms");
        for (var i = 0; i < 3; i++)
        {
            await Server.WaitPost(() =>
            {
                var ev = new CommunicationConsoleAnnouncementEvent(console, SEntMan.GetComponent<CommunicationsConsoleComponent>(console), "hello", null);
                SEntMan.EventBus.RaiseEvent(EventSource.Local, ref ev);
                Assert.That(ev.Text == "hello", Is.EqualTo(i == 2), $"Announcement {i} was wrong: {ev.Text}");
            });
        }
    }

    [Test]
    public async Task TelecomsDistortRadio()
    {
        await SetupStation();
        var server = await Spawn("TelecomServerFilled");
        await Server.WaitPost(() => SEntMan.GetComponent<ApcPowerReceiverComponent>(server).NeedsPower = false);
        await RunTicks(5);

        var message = new string('a', 500);
        Assert.That(await Distort(message), Is.EqualTo(message));

        await StartRule("DegradationTelecoms");
        Assert.That(SEntMan.HasComponent<FaultyTelecomServerComponent>(server));
        Assert.That(await Distort(message), Is.Not.EqualTo(message));
        Assert.That(await Distort(message, "NoSuchChannel"), Is.EqualTo(message), "It must only spoil its own channels");

        // the working one has to take over
        var spare = await Spawn("TelecomServerFilled");
        await Server.WaitPost(() => SEntMan.GetComponent<ApcPowerReceiverComponent>(spare).NeedsPower = false);
        await RunTicks(5);
        Assert.That(await Distort(message), Is.EqualTo(message));
    }

    /// <summary>
    /// People who aren't on the station must not break its airlocks.
    /// </summary>
    [Test]
    public async Task OutsidersDoNotJamAirlocks()
    {
        await SetupStation();
        await Server.WaitPost(() =>
        {
            var map = SEntMan.System<SharedMapSystem>().CreateMap(out _);
            SEntMan.System<SharedTransformSystem>().SetCoordinates(SPlayer, new EntityCoordinates(map, default));
        });
        await StartRule("DegradationAirlocks");
        Assert.That(SEntMan.HasComponent<AirlockFailerComponent>(SPlayer), Is.False);
    }

    /// <summary>
    /// A generator without power has to look empty after losing its charge.
    /// </summary>
    [Test]
    public async Task DischargeUpdatesUnpoweredGenerator()
    {
        var generator = await Spawn("GravityGenerator");
        await Server.WaitPost(() =>
        {
            var appearance = SEntMan.System<SharedAppearanceSystem>();
            SEntMan.GetComponent<PowerChargeComponent>(generator).Charge = 1;
            appearance.SetData(generator, PowerChargeVisuals.Charge, 1f);
            SEntMan.System<PowerChargeSystem>().Discharge(generator);
            Assert.That(appearance.TryGetData<float>(generator, PowerChargeVisuals.Charge, out var charge));
            Assert.That(charge, Is.Zero);
        });
    }

    /// <summary>
    /// Turbulence has to throw people who stand and leave the buckled ones alone.
    /// </summary>
    [Test]
    public async Task TurbulenceThrowsUnbuckled()
    {
        await SetupStation();
        var seated = await Spawn("MobHuman");
        var chair = await Spawn("Chair");
        await Server.WaitPost(() => Assert.That(_buckle.TryBuckle(seated, seated, chair, popup: false)));

        await Server.WaitPost(() =>
        {
            _ticker.StartGameRule(Turbulence, out var rule);
            Assert.That(rule, Is.Not.Null);
            // the first start only begins the delay after the announcement
            _ticker.StartGameRule(rule!.Value);
            SEntMan.GetComponent<TurbulenceRuleComponent>(rule.Value).NextJerk = STiming.CurTime;
        });
        await RunTicks(2);

        Assert.That(SEntMan.HasComponent<StunnedComponent>(SPlayer), "Standing people must be stunned");
        Assert.That(SEntMan.HasComponent<ThrownItemComponent>(SPlayer), "Standing people must be thrown");
        Assert.That(SEntMan.HasComponent<StunnedComponent>(seated), Is.False, "Buckled people must not be stunned");
        Assert.That(SEntMan.GetComponent<BuckleComponent>(seated).Buckled, "Buckled people must stay in their seat");
    }

    /// <summary>
    /// Every event in the table has to start and end on a station that has nothing to break.
    /// </summary>
    [Test]
    public async Task EventsDoNothingOnEmptyStation()
    {
        await SetupStation();
        var ids = new List<EntProtoId>();
        await Server.WaitPost(() => ids.AddRange(_table.GetSpawns(_proto.Index<EntityTablePrototype>(EventsTable).Table)));
        Assert.That(ids, Has.Count.EqualTo(7));

        foreach (var id in ids)
        {
            await StartRule(id);
        }
    }

    private async Task StartRule(EntProtoId id)
    {
        await Server.WaitPost(() => _ticker.StartGameRule(id));
        await RunTicks(2);
    }

    private async Task<string> Distort(string message, string channel = "Common")
    {
        var result = string.Empty;
        await Server.WaitPost(() =>
        {
            var ev = new DistortRadioMessageEvent(MapData.MapId, channel, message);
            SEntMan.EventBus.RaiseEvent(EventSource.Local, ref ev);
            result = ev.Message;
        });
        return result;
    }

    private new async Task<EntityUid> Spawn(string id)
    {
        var uid = EntityUid.Invalid;
        await Server.WaitPost(() => uid = SEntMan.SpawnEntity(id, SEntMan.GetCoordinates(TargetCoords)));
        await RunTicks(2);
        return uid;
    }

    private async Task SetupStation()
    {
        await Server.WaitPost(() =>
        {
            var map = _proto.Index<GameMapPrototype>(StationId);
            _station.InitializeNewStation(map.Stations["Station"], [MapData.Grid], StationId, map);
        });
        await RunTicks(3);
    }
}
