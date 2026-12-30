#nullable enable
using System.Linq;
using System.Numerics;
using Content.Client._BW.NanoParty;
using Content.Shared._BW.NanoParty;
using Content.Shared.Power.Components;
using Content.Shared.SurveillanceCamera;
using Robust.Client.UserInterface;
using Robust.Server.GameObjects;
using Robust.Shared.GameObjects;

namespace Content.IntegrationTests.Tests._BW.NanoParty;

public sealed class NanoPartyTelevisionTest : NanoPartyTestBase
{
    [TestCase("ComputerTelevision")]
    [TestCase("WallmountTelevision")]
    public async Task TelevisionShowsArena(string prototype)
    {
        var players = await CreatePlayers(3);
        var (watcher, body) = players[0];
        EntityUid television = default;
        var ui = Server.System<UserInterfaceSystem>();
        await Server.WaitPost(() =>
        {
            television = SSpawnAtPosition(prototype, SComp<TransformComponent>(body).Coordinates.Offset(new Vector2(0.5f, 0)));
            SEntMan.RemoveComponent<Content.Server.Power.Components.ApcPowerReceiverComponent>(television);
            SComp<NanoPartyTelevisionComponent>(television).On = false;
        });
        await RunTicksSync(10);
        Assert.That(SEntMan.System<SharedUserInterfaceSystem>().HasUi(television, SurveillanceCameraMonitorUiKey.Key), "The camera monitor is gone");

        await Play(players.Skip(1).Select(player => player.Session), "BWNanoPartyTestSaws");
        Assert.That(SComp<NanoPartyTelevisionComponent>(television).On, "The set did not turn on for the show");

        await Server.WaitAssertion(() => Assert.That(ui.TryOpenUi(television, NanoPartyTelevisionUiKey.Key, body)));
        await RunTicksSync(10);
        Assert.That(watcher.ViewSubscriptions, Has.Member(SGetEntity(Show.Camera)), "The watcher gets no picture");
        await Client.WaitAssertion(() =>
        {
            var windows = Client.ResolveDependency<IUserInterfaceManager>().WindowRoot.Children.OfType<NanoPartyTelevisionWindow>().ToList();
            Assert.That(windows, Has.Count.EqualTo(1));
            var show = Client.System<Content.Client._BW.NanoParty.NanoPartySystem>().GetShow();
            Assert.That(show, Is.Not.Null);
            Assert.That(show!.Contestants, Has.Count.EqualTo(2));
            var camera = CEntMan.GetEntity(show.Camera);
            Assert.That(CEntMan.EntityExists(camera), "The camera did not reach the client");
            Assert.That(CEntMan.GetComponent<NanoPartyCameraComponent>(camera!.Value).Zoom, Is.EqualTo(1.05f), "The zoom did not reach the client");
        });

        await Server.WaitPost(() => SEntMan.EventBus.RaiseLocalEvent(television, new NanoPartyTelevisionChannelMessage(1) { Actor = body, UiKey = NanoPartyTelevisionUiKey.Key, Entity = SEntMan.GetNetEntity(television) }, true));
        await RunTicksSync(5);
        var camera = Get(players[1].Session).Camera!.Value;
        Assert.Multiple(() =>
        {
            Assert.That(watcher.ViewSubscriptions, Has.Member(camera), "The channel did not change");
            Assert.That(watcher.ViewSubscriptions, Has.No.Member(SGetEntity(Show.Camera)));
        });

        await Server.WaitPost(() => Party.Eliminate(Body(players[1].Session), "NanoPartyHostSaw", true));
        await RunTicksSync(5);
        Assert.That(watcher.ViewSubscriptions, Has.Member(SGetEntity(Show.Camera)), "The picture did not go back to the main camera");

        await Server.WaitPost(() => ui.CloseUi(television, NanoPartyTelevisionUiKey.Key, body));
        await RunTicksSync(5);
        Assert.That(watcher.ViewSubscriptions, Is.Empty, "The watcher still gets the picture");
    }

    [Test]
    public async Task ViewFollowsWatcher()
    {
        var players = await CreatePlayers(3);
        var (watcher, body) = players[0];
        var televisions = new EntityUid[2];
        var ui = Server.System<UserInterfaceSystem>();
        await Server.WaitPost(() =>
        {
            for (var i = 0; i < televisions.Length; i++)
            {
                televisions[i] = SSpawnAtPosition("ComputerTelevision", SComp<TransformComponent>(body).Coordinates.Offset(new Vector2(0.5f, 0)));
                SEntMan.RemoveComponent<Content.Server.Power.Components.ApcPowerReceiverComponent>(televisions[i]);
            }
        });
        await RunTicksSync(10);

        await Play(players.Skip(1).Select(player => player.Session), "BWNanoPartyTestSaws");
        await Server.WaitAssertion(() =>
        {
            foreach (var television in televisions)
            {
                Assert.That(ui.TryOpenUi(television, NanoPartyTelevisionUiKey.Key, body));
            }
        });
        await RunTicksSync(5);
        var camera = SGetEntity(Show.Camera);
        Assert.That(watcher.ViewSubscriptions, Has.Member(camera));

        await Server.WaitPost(() => ui.CloseUi(televisions[0], NanoPartyTelevisionUiKey.Key, body));
        await RunTicksSync(5);
        Assert.That(watcher.ViewSubscriptions, Has.Member(camera), "Closing one set turned off the other");

        EntityUid other = default;
        await Server.WaitPost(() =>
        {
            other = SSpawnAtPosition("MobHuman", SComp<TransformComponent>(body).Coordinates);
            Minds.Visit(Minds.GetMind(body)!.Value, other);
        });
        await RunTicksSync(5);
        Assert.That(watcher.AttachedEntity, Is.EqualTo(other));
        Assert.That(watcher.ViewSubscriptions, Has.No.Member(camera), "The picture followed the watcher into another body");

        await Server.WaitPost(() => Minds.UnVisit(Minds.GetMind(body)!.Value));
        await RunTicksSync(5);
        Assert.That(watcher.AttachedEntity, Is.EqualTo(body));
        Assert.That(watcher.ViewSubscriptions, Has.Member(camera), "The open set shows nothing after the return");

        await Server.WaitPost(() => ui.CloseUi(televisions[1], NanoPartyTelevisionUiKey.Key, body));
        await RunTicksSync(5);
        Assert.That(watcher.ViewSubscriptions, Is.Empty);
    }

    [Test]
    public async Task ContestantSeesHud()
    {
        var players = await CreatePlayers(2);
        await Start(players.Select(player => player.Session), Party.GetTests().Select(test => test.Id).ToArray());
        foreach (var stage in new[]
                 {
                     NanoPartyStage.Briefing, NanoPartyStage.Countdown, NanoPartyStage.Playing,
                     NanoPartyStage.Results, NanoPartyStage.Briefing,
                 })
        {
            await CheckHud(true);
            await Skip(stage);
            await RunTicksSync(5);
        }

        await Server.WaitPost(() => Party.Stop(null));
        await RunTicksSync(10);
        await CheckHud(false);
    }

    private async Task CheckHud(bool visible)
    {
        await RunTicksSync(5);
        await Client.WaitAssertion(() =>
        {
            var hud = Client.ResolveDependency<IUserInterfaceManager>().PopupRoot.Children.OfType<NanoPartyHud>().Single();
            Assert.That(hud.Visible, Is.EqualTo(visible), $"Stage {Show.Stage}");
        });
    }
}
