using System.Numerics;
using System.Linq;
using System.Reflection;
using Content.Goobstation.Common.Traits;
using Content.Goobstation.Shared.StationRadio.Components;
using Content.Server.Audio.Jukebox;
using Content.Server.Instruments;
using Content.Shared.Audio.Jukebox;
using Content.Shared.Damage.Systems;
using Content.Shared.Instruments;
using Content.Trauma.Shared._BW.Mood;
using Robust.Server.Audio;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.IntegrationTests.Tests._BW.Mood;

public sealed class MoodMusicTest : GameTest
{
    private static readonly EntProtoId Human = "MobHuman";
    private static readonly ProtoId<JukeboxPrototype> Track = "FlipFlap";
    private static readonly ProtoId<MoodEffectPrototype> Music = "MoodMusic";

    public override PoolSettings PoolSettings => PsDisconnected;

    [SidedDependency(Side.Server)] private AudioSystem _audio = default!;
    [SidedDependency(Side.Server)] private JukeboxSystem _jukebox = default!;
    [SidedDependency(Side.Server)] private SharedGodmodeSystem _godmode = default!;

    [Test]
    [TestCase("Jukebox")]
    [TestCase("VinylPlayer")]
    [TestCase("HarmonicaInstrument")]
    public async Task MusicRaisesMood(string source)
    {
        var map = await Pair.CreateTestMap();
        EntityUid near = default;
        EntityUid far = default;
        EntityUid deaf = default;
        EntityUid player = default;
        await Server.WaitPost(() =>
        {
            near = SpawnListener(map.GridCoords.Offset(new Vector2(5f, 0f)));
            far = SpawnListener(map.GridCoords.Offset(new Vector2(12f, 0f)));
            deaf = SpawnListener(map.GridCoords);
            SEntMan.EnsureComponent<DeafComponent>(deaf);
            player = SSpawnAtPosition(source, map.GridCoords);
        });
        await RunSeconds(2);
        Assert.That(HearsMusic(near), Is.False, "Silence counted as music");

        await Server.WaitPost(() => Play(player));
        if (source == "HarmonicaInstrument")
        {
            await RunSeconds(2);
            Assert.That(HearsMusic(near), Is.False, "Opening a silent instrument gave a bonus");
            await Server.WaitPost(() =>
            {
                SComp<InstrumentComponent>(player).LastNoteAt = Server.ResolveDependency<IGameTiming>().CurTime;
            });
        }
        await RunSeconds(2);
        Assert.Multiple(() =>
        {
            Assert.That(HearsMusic(near), "Music gives nothing");
            Assert.That(HearsMusic(far), Is.False, "Music is heard too far away");
            Assert.That(HearsMusic(deaf), Is.False, "The deaf hear music");
        });

        await Server.WaitPost(() => SDeleteNow(player));
        await RunSeconds(62);
        Assert.That(HearsMusic(near), Is.False, "Music is heard long after it ended");
    }

    private EntityUid SpawnListener(EntityCoordinates coordinates)
    {
        var uid = SSpawnAtPosition(Human, coordinates);
        _godmode.EnableGodmode(uid);
        SEntMan.AddComponent<MoodComponent>(uid);
        return uid;
    }

    private bool HearsMusic(EntityUid uid)
    {
        return SComp<MoodComponent>(uid).Effects.Keys.Any(x => x == Music);
    }

    private void Play(EntityUid uid)
    {
        if (SEntMan.HasComponent<JukeboxComponent>(uid))
        {
            _jukebox.SetSelectedTrack(uid, Track);
            _jukebox.TryPlay(uid);
            return;
        }

        if (STryComp<VinylPlayerComponent>(uid, out var vinyl))
        {
            vinyl.SoundEntity = _audio.PlayPvs(SProtoMan.Index(Track).Path, uid)!.Value.Entity;
            return;
        }

        SEntMan.EnsureComponent<ActiveInstrumentComponent>(uid);
        typeof(SharedInstrumentComponent)
            .GetProperty(nameof(SharedInstrumentComponent.Playing), BindingFlags.Instance | BindingFlags.Public)!
            .SetValue(SComp<InstrumentComponent>(uid), true);
    }
}
