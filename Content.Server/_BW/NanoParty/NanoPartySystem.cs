using System.Linq;
using Content.Server.Administration.Logs;
using Content.Server.Chat.Systems;
using Content.Server.GameTicking;
using Content.Shared._BW.NanoParty;
using Content.Shared.Database;
using Content.Shared.GameTicking;
using Robust.Server.GameObjects;
using Robust.Server.GameStates;
using Robust.Server.Player;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Network;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._BW.NanoParty;

public sealed partial class NanoPartySystem : SharedNanoPartySystem
{
    public const int MaxContestants = 16;

    private static readonly EntProtoId ShowId = "BWNanoPartyShow";
    private static readonly SoundSpecifier TickSound = new SoundPathSpecifier("/Audio/Effects/beep1.ogg");
    private static readonly SoundSpecifier GoSound = new SoundPathSpecifier("/Audio/Weapons/boxingbell.ogg");
    private static readonly SoundSpecifier OpeningSound = new SoundPathSpecifier("/Audio/Machines/vending_jingle.ogg");
    private static readonly SoundSpecifier ResultsSound = new SoundPathSpecifier("/Audio/Effects/double_beep.ogg");
    private static readonly SoundSpecifier FinaleSound = new SoundPathSpecifier("/Audio/Effects/church_bell1.ogg");

    [Dependency] private ChatSystem _chat = default!;
    [Dependency] private IAdminLogManager _adminLog = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPlayerManager _players = default!;
    [Dependency] private IRobustRandom _random = default!;
    [Dependency] private PvsOverrideSystem _pvs = default!;
    [Dependency] private ServerGameTicker _ticker = default!;
    [Dependency] private SharedAudioSystem _audio = default!;

    private readonly List<NanoPartyContestant> _contestants = [];
    private readonly List<EntProtoId> _programme = [];
    private readonly List<NanoPartyContestant> _outOrder = [];
    private readonly List<NanoPartyContestant> _finishOrder = [];
    private Entity<NanoPartyTestComponent, NanoPartyArenaComponent>? _arena;
    private NanoPartyConditions _conditions;
    private bool _ending;
    private int _counted;

    public event Action? OnShowChanged;

    public IReadOnlyList<NanoPartyContestant> Contestants => _contestants;

    public Entity<NanoPartyTestComponent, NanoPartyArenaComponent>? Arena => _arena;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<RoundRestartCleanupEvent>(OnRoundRestart);
        SubscribeLocalEvent<GameRunLevelChangedEvent>(OnRunLevelChanged);
        InitializeContestants();
        InitializeBroadcast();
    }

    private void OnRunLevelChanged(GameRunLevelChangedEvent args)
    {
        if (args.New == GameRunLevel.PostRound)
            Stop(null);
    }

    private void OnRoundRestart(RoundRestartCleanupEvent args)
    {
        _contestants.Clear();
        _programme.Clear();
        _outOrder.Clear();
        _finishOrder.Clear();
        _viewers.Clear();
        _arena = null;
        _storage = null;
        _ending = false;
        OnShowChanged?.Invoke();
    }

    public bool TryStart(
        ICommonSession? admin,
        IReadOnlyCollection<NetUserId> users,
        IReadOnlyCollection<EntProtoId> tests,
        NanoPartyConditions conditions,
        out string? error)
    {
        error = null;
        if (_ticker.RunLevel != GameRunLevel.InRound)
            error = Loc.GetString("nanoparty-error-no-round");
        else if (IsOnAir)
            error = Loc.GetString("nanoparty-error-on-air");
        else if (users.Count > MaxContestants)
            error = Loc.GetString("nanoparty-error-too-many", ("max", MaxContestants));

        var programme = tests.Distinct().Where(id => TryGetTest(id, out _)).ToList();
        if (error == null && programme.Count == 0)
            error = Loc.GetString("nanoparty-error-no-tests");

        if (error != null)
            return false;

        _contestants.Clear();
        foreach (var user in users.Distinct())
        {
            if (_players.TryGetSessionById(user, out var session) && GetCandidateStatus(session) is NanoPartyCandidateStatus.Ready or NanoPartyCandidateStatus.Observer)
                _contestants.Add(new NanoPartyContestant(_contestants.Count + 1, user, GetCharacterName(session!)));
        }

        if (_contestants.Count == 0)
        {
            error = Loc.GetString("nanoparty-error-no-contestants");
            return false;
        }

        if (conditions.Shuffle)
            _random.Shuffle(programme);

        _programme.Clear();
        _programme.AddRange(programme);
        _conditions = conditions;
        _ending = false;

        var show = EnsureShow();
        show.Comp.Round = 0;
        show.Comp.Rounds = _programme.Count;
        show.Comp.Test = null;
        show.Comp.Camera = null;
        show.Comp.Signal = null;
        TurnTelevisionsOn();
        SetStage(show, NanoPartyStage.Opening, show.Comp.OpeningTime);

        var names = string.Join(", ", _contestants.Select(contestant => contestant.Name));
        _adminLog.Add(LogType.AdminCommands, LogImpact.High,
            $"{admin?.Name ?? "SERVER"} started NanoParty with {names}, losers stay: {conditions.LosersStay}");

        if (conditions.Announce)
        {
            _chat.DispatchGlobalAnnouncement(
                Loc.GetString("nanoparty-announcement", ("names", names)),
                Loc.GetString("nanoparty-announcer"),
                colorOverride: Color.FromHex("#D0A052"));
        }

        PlayEverywhere(OpeningSound);
        Say("NanoPartyHostOpening");
        return true;
    }

    public bool Stop(ICommonSession? admin)
    {
        if (!TryGetShow(out var show) || show.Comp.Stage == NanoPartyStage.Off)
            return false;

        _adminLog.Add(LogType.AdminCommands, LogImpact.High, $"{admin?.Name ?? "SERVER"} stopped NanoParty");
        Say("NanoPartyHostStopped");
        Close(show, null);
        return true;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (!TryGetShow(out var show) || show.Comp.Stage == NanoPartyStage.Off)
            return;

        UpdateSpectators();
        UpdateCamera(frameTime);

        if (show.Comp.Stage == NanoPartyStage.Countdown)
            Count(show);

        if (_timing.CurTime >= show.Comp.StageEnd)
            Advance(show);
    }

    private void Advance(Entity<NanoPartyShowComponent> show)
    {
        switch (show.Comp.Stage)
        {
            case NanoPartyStage.Opening:
                CollectContestants();
                if (_contestants.Count == 0)
                    Close(show, null);
                else
                    BeginRound(show);
                break;
            case NanoPartyStage.Briefing:
                _counted = 0;
                SetStage(show, NanoPartyStage.Countdown, show.Comp.CountdownTime);
                break;
            case NanoPartyStage.Countdown:
                BeginPlay(show);
                break;
            case NanoPartyStage.Playing:
                EndRound(show);
                break;
            case NanoPartyStage.Results:
                if (show.Comp.Round < _programme.Count)
                    BeginRound(show);
                else
                    BeginFinale(show);
                break;
            case NanoPartyStage.Finale:
                Close(show, GetWinner());
                break;
        }
    }

    private void BeginRound(Entity<NanoPartyShowComponent> show)
    {
        var id = _programme[show.Comp.Round];
        show.Comp.Round++;
        show.Comp.Test = id;
        show.Comp.Signal = null;
        _outOrder.Clear();
        _finishOrder.Clear();
        _ending = false;

        var old = _arena;
        var arena = BuildArena(id);
        _arena = arena;
        show.Comp.Camera = GetNetEntity(arena.Comp2.Camera);

        var bodies = SpawnBodies(arena.Comp2);
        if (old is { } previous)
            _map.DeleteMap(previous.Comp2.MapId);

        var built = new NanoPartyTestBuiltEvent(bodies);
        RaiseLocalEvent(arena, ref built);

        SetStage(show, NanoPartyStage.Briefing, show.Comp.BriefingTime);
        PlayEverywhere(ResultsSound);
        Say("NanoPartyHostBriefing", ("test", Loc.GetString(arena.Comp1.Title)));
    }

    private void Count(Entity<NanoPartyShowComponent> show)
    {
        var passed = (int) (_timing.CurTime - show.Comp.StageStart).TotalSeconds + 1;
        if (passed <= _counted)
            return;

        _counted = passed;
        PlayEverywhere(TickSound);
    }

    private void BeginPlay(Entity<NanoPartyShowComponent> show)
    {
        if (_arena is not { } arena)
        {
            Close(show, null);
            return;
        }

        foreach (var contestant in _contestants)
        {
            if (contestant.Playing && contestant.Body is { } body)
                Release(body);
        }

        arena.Comp2.InPlay = true;
        SetStage(show, NanoPartyStage.Playing, arena.Comp1.Duration);
        PlayEverywhere(GoSound);

        var started = new NanoPartyTestStartedEvent();
        RaiseLocalEvent(arena, ref started);
        CheckRoundEnd();
    }

    private void CheckRoundEnd()
    {
        if (_ending || _arena is not { Comp2.InPlay: true } arena || !TryGetShow(out var show))
            return;

        var left = _contestants.Count(contestant => contestant.Playing);
        var enough = !arena.Comp1.Race && _contestants.Count > 1 ? 1 : 0;
        if (left > enough)
            return;

        _ending = true;
        show.Comp.StageEnd = _timing.CurTime + show.Comp.AftermathTime;
        Dirty(show);
    }

    private void EndRound(Entity<NanoPartyShowComponent> show)
    {
        if (_arena is { } arena)
        {
            arena.Comp2.InPlay = false;
            var ended = new NanoPartyTestEndedEvent();
            RaiseLocalEvent(arena, ref ended);
        }

        for (var i = 0; i < _outOrder.Count; i++)
        {
            _outOrder[i].Score += i;
        }

        for (var i = 0; i < _finishOrder.Count; i++)
        {
            _finishOrder[i].Score += _contestants.Count - i;
        }

        foreach (var contestant in _contestants)
        {
            if (!contestant.Playing)
                continue;

            contestant.Score += _arena is { Comp1.Race: true } ? _outOrder.Count : _contestants.Count;
            if (contestant.Body is { } body)
                Hold(body);
        }

        show.Comp.Signal = null;
        SetStage(show, NanoPartyStage.Results, show.Comp.ResultsTime);
        PlayEverywhere(ResultsSound);
        Say(_contestants.Any(contestant => contestant.Status != NanoPartyContestantStatus.Out)
            ? "NanoPartyHostResults"
            : "NanoPartyHostNobody");
    }

    private void BeginFinale(Entity<NanoPartyShowComponent> show)
    {
        var winner = GetWinner();
        show.Comp.LastWinner = winner?.Name;
        SetStage(show, NanoPartyStage.Finale, show.Comp.FinaleTime);
        PlayEverywhere(FinaleSound);
        if (winner != null)
            Say("NanoPartyHostWinner", ("name", winner.Name), ("number", winner.Number));
        else
            Say("NanoPartyHostNobody");
    }

    private NanoPartyContestant? GetWinner()
    {
        var best = _contestants.OrderByDescending(contestant => contestant.Score).FirstOrDefault();
        return best is { Score: > 0 } ? best : null;
    }

    private void Close(Entity<NanoPartyShowComponent> show, NanoPartyContestant? winner)
    {
        var finished = show.Comp.Stage == NanoPartyStage.Finale;
        ReturnContestants(contestant => !finished || !_conditions.LosersStay || contestant == winner);

        if (_arena is { } arena)
            _map.DeleteMap(arena.Comp2.MapId);

        _arena = null;
        _contestants.Clear();
        _programme.Clear();
        _outOrder.Clear();
        _finishOrder.Clear();

        show.Comp.Test = null;
        show.Comp.Camera = null;
        show.Comp.Signal = null;
        show.Comp.HostLine = null;
        SetStage(show, NanoPartyStage.Off, TimeSpan.Zero);
    }

    private Entity<NanoPartyShowComponent> EnsureShow()
    {
        if (TryGetShow(out var show))
            return show;

        var uid = Spawn(ShowId);
        _pvs.AddGlobalOverride(uid);
        return (uid, Comp<NanoPartyShowComponent>(uid));
    }

    private void SetStage(Entity<NanoPartyShowComponent> show, NanoPartyStage stage, TimeSpan duration)
    {
        show.Comp.Stage = stage;
        show.Comp.StageStart = _timing.CurTime;
        show.Comp.StageEnd = _timing.CurTime + duration;
        UpdateShow();
        UpdateTelevisions();
        OnShowChanged?.Invoke();
    }

    private void UpdateShow()
    {
        if (!TryGetShow(out var show))
            return;

        show.Comp.Contestants = _contestants
            .Select(contestant => new NanoPartyContestantInfo(
                contestant.Number,
                contestant.User,
                contestant.Name,
                contestant.Score,
                contestant.Status,
                contestant.Playing && Exists(contestant.Camera) ? GetNetEntity(contestant.Camera) : null))
            .ToList();
        Dirty(show);
    }

    public void SetSignal(string? signal)
    {
        if (!TryGetShow(out var show) || show.Comp.Signal == signal)
            return;

        show.Comp.Signal = signal;
        Dirty(show);
    }
}
