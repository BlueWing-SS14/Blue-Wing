#nullable enable
using System.Linq;
using System.Numerics;
using Content.Server._BW.NanoParty;
using Content.Shared._BW.NanoParty;
using Content.Shared.Mind.Components;
using Content.Shared.Movement.Components;
using Robust.Client.Input;
using Robust.Shared.GameObjects;
using Robust.Shared.Input;
using Robust.Shared.Maths;
using ClientInputSystem = Robust.Client.GameObjects.InputSystem;

namespace Content.IntegrationTests.Tests._BW.NanoParty;

public sealed class NanoPartyMovementTest : NanoPartyTestBase
{
    private static readonly (BoundKeyFunction Key, Vector2i Way)[] Ways =
    [
        (EngineKeyFunctions.MoveUp, Vector2i.Up),
        (EngineKeyFunctions.MoveDown, Vector2i.Down),
        (EngineKeyFunctions.MoveLeft, Vector2i.Left),
        (EngineKeyFunctions.MoveRight, Vector2i.Right),
    ];

    [Test]
    public async Task ContestantWalksInEveryTest()
    {
        var player = (await CreatePlayers(1)).Single().Session;
        var tests = Party.GetTests().Select(test => test.Id).ToArray();
        await Start([player], tests);
        await Skip(NanoPartyStage.Briefing);

        for (var round = 0; round < tests.Length; round++)
        {
            var body = Body(player);
            await RunTicksSync(10);
            var held = await Walk(body);
            Assert.Multiple(() =>
            {
                Assert.That(held.Server, Is.LessThan(0.05f), $"{tests[round]}: a contestant walks during the briefing");
                Assert.That(SHasComp<MindExaminableComponent>(body), Is.False, $"{tests[round]}: a contestant looks catatonic");
            });

            await Skip(NanoPartyStage.Countdown);
            await Skip(NanoPartyStage.Playing);
            await RunTicksSync(10);
            var free = await Walk(body);
            Assert.Multiple(() =>
            {
                Assert.That(SComp<InputMoverComponent>(body).CanMove, $"{tests[round]}: the server holds a contestant");
                Assert.That(CComp<InputMoverComponent>(ToClientUid(body)).CanMove, $"{tests[round]}: the client holds a contestant");
                Assert.That(free.Server, Is.GreaterThan(0.4f), $"{tests[round]}: a contestant does not walk");
                Assert.That(free.Client, Is.GreaterThan(0.4f), $"{tests[round]}: a contestant does not walk on the client");
            });

            await Skip(NanoPartyStage.Results);
            await Skip(round + 1 < tests.Length ? NanoPartyStage.Briefing : NanoPartyStage.Finale);
        }
    }

    private async Task<(float Server, float Client)> Walk(EntityUid body)
    {
        var tile = Arena.GetMarks(NanoPartySystem.SpawnMark)
            .MinBy(mark => (Center(mark) - SComp<TransformComponent>(body).LocalPosition).LengthSquared());
        var (key, _) = Ways.MaxBy(way => Enumerable.Range(1, 3).TakeWhile(step => !Arena.Solid.Contains(tile + way.Way * step)).Count());

        var client = ToClientUid(body);
        var server = SComp<TransformComponent>(body).LocalPosition;
        var predicted = CComp<TransformComponent>(client).LocalPosition;
        await Press(key, BoundKeyState.Down);
        await RunSeconds(0.5f);
        await Press(key, BoundKeyState.Up);
        await RunTicksSync(2);
        return ((SComp<TransformComponent>(body).LocalPosition - server).Length(),
            (CComp<TransformComponent>(client).LocalPosition - predicted).Length());
    }

    private async Task Press(BoundKeyFunction key, BoundKeyState state)
    {
        await Client.WaitPost(() =>
        {
            var timing = Client.Timing;
            var id = Client.ResolveDependency<IInputManager>().NetworkBindMap.KeyFunctionID(key);
            var message = new ClientFullInputCmdMessage(timing.CurTick, timing.TickFraction, id) { State = state };
            Client.System<ClientInputSystem>().HandleInputCommand(Client.Session, key, message);
        });
    }
}
