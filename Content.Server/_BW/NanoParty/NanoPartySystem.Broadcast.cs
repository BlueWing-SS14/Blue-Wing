using System.Linq;
using Content.Server.Chat.Managers;
using Content.Shared._BW.NanoParty;
using Content.Shared.Chat;
using Content.Shared.Dataset;
using Content.Shared.Power;
using Content.Shared.UserInterface;
using Robust.Server.GameObjects;
using Robust.Shared.Audio;
using Robust.Shared.Player;
using Robust.Shared.Prototypes;
using Robust.Shared.Random;
using Robust.Shared.Utility;

namespace Content.Server._BW.NanoParty;

public sealed partial class NanoPartySystem
{
    [Dependency] private IChatManager _chatManager = default!;
    [Dependency] private SharedAppearanceSystem _appearance = default!;
    [Dependency] private ViewSubscriberSystem _viewSubscriber = default!;

    private readonly Dictionary<(EntityUid Television, ICommonSession Session), EntityUid?> _viewers = [];

    private void InitializeBroadcast()
    {
        SubscribeLocalEvent<NanoPartyTelevisionComponent, MapInitEvent>(OnTelevisionInit);
        SubscribeLocalEvent<NanoPartyTelevisionComponent, ComponentShutdown>(OnTelevisionShutdown);
        SubscribeLocalEvent<NanoPartyTelevisionComponent, PowerChangedEvent>(OnTelevisionPowerChanged);
        SubscribeLocalEvent<NanoPartyContestantComponent, EntitySpokeEvent>(OnContestantSpoke);
        SubscribeLocalEvent<PlayerAttachedEvent>(OnPlayerAttached);
        SubscribeLocalEvent<PlayerDetachedEvent>(OnPlayerDetached);

        Subs.BuiEvents<NanoPartyTelevisionComponent>(NanoPartyTelevisionUiKey.Key, subs =>
        {
            subs.Event<BoundUIOpenedEvent>(OnTelevisionOpened);
            subs.Event<BoundUIClosedEvent>(OnTelevisionClosed);
            subs.Event<NanoPartyTelevisionPowerMessage>(OnTelevisionPower);
            subs.Event<NanoPartyTelevisionChannelMessage>(OnTelevisionChannel);
            subs.Event<NanoPartyTelevisionVolumeMessage>(OnTelevisionVolume);
        });
    }

    private void OnTelevisionInit(Entity<NanoPartyTelevisionComponent> ent, ref MapInitEvent args)
    {
        UpdateTelevision(ent);
    }

    private void OnTelevisionShutdown(Entity<NanoPartyTelevisionComponent> ent, ref ComponentShutdown args)
    {
        foreach (var key in _viewers.Keys.Where(key => key.Television == ent.Owner).ToArray())
        {
            SetView(key, null);
            _viewers.Remove(key);
        }
    }

    private void OnTelevisionPowerChanged(Entity<NanoPartyTelevisionComponent> ent, ref PowerChangedEvent args)
    {
        if (!args.Powered)
            Ui.CloseUi(ent.Owner, NanoPartyTelevisionUiKey.Key);
    }

    private void OnTelevisionOpened(Entity<NanoPartyTelevisionComponent> ent, ref BoundUIOpenedEvent args)
    {
        if (!_players.TryGetSessionByEntity(args.Actor, out var session))
            return;

        _viewers.TryAdd((ent, session), null);
        UpdateViewers(ent);
    }

    private void OnTelevisionClosed(Entity<NanoPartyTelevisionComponent> ent, ref BoundUIClosedEvent args)
    {
        foreach (var key in _viewers.Keys.Where(key => key.Television == ent.Owner).ToArray())
        {
            if (key.Session.AttachedEntity is { } watcher && watcher != args.Actor)
                continue;

            SetView(key, null);
            _viewers.Remove(key);
        }
    }

    private void OnPlayerAttached(PlayerAttachedEvent args)
    {
        foreach (var (uid, key) in Ui.GetActorUis(args.Entity))
        {
            if (key is not NanoPartyTelevisionUiKey.Key || !TryComp<NanoPartyTelevisionComponent>(uid, out var television))
                continue;

            _viewers.TryAdd((uid, args.Player), null);
            UpdateViewers((uid, television));
        }
    }

    private void OnPlayerDetached(PlayerDetachedEvent args)
    {
        foreach (var key in _viewers.Keys.Where(key => key.Session == args.Player).ToArray())
        {
            SetView(key, null);
            _viewers.Remove(key);
        }
    }

    private void OnTelevisionPower(Entity<NanoPartyTelevisionComponent> ent, ref NanoPartyTelevisionPowerMessage args)
    {
        ent.Comp.On = args.On;
        Dirty(ent);
        UpdateTelevision(ent);
    }

    private void OnTelevisionChannel(Entity<NanoPartyTelevisionComponent> ent, ref NanoPartyTelevisionChannelMessage args)
    {
        ent.Comp.Channel = Math.Clamp(args.Channel, 0, MaxContestants);
        Dirty(ent);
        UpdateTelevision(ent);
    }

    private void OnTelevisionVolume(Entity<NanoPartyTelevisionComponent> ent, ref NanoPartyTelevisionVolumeMessage args)
    {
        ent.Comp.Volume = Math.Clamp(args.Volume, 0, NanoPartyTelevisionComponent.MaxVolume);
        Dirty(ent);
    }

    private void TurnTelevisionsOn()
    {
        var query = EntityQueryEnumerator<NanoPartyTelevisionComponent>();
        while (query.MoveNext(out var uid, out var television))
        {
            if (television.On || !television.TurnsOnForShow)
                continue;

            television.On = true;
            Dirty(uid, television);
        }
    }

    private void UpdateTelevisions()
    {
        var query = EntityQueryEnumerator<NanoPartyTelevisionComponent>();
        while (query.MoveNext(out var uid, out var television))
        {
            UpdateTelevision((uid, television));
        }
    }

    private void UpdateTelevision(Entity<NanoPartyTelevisionComponent> ent)
    {
        _appearance.SetData(ent, NanoPartyTelevisionVisuals.OnAir, ent.Comp.On && IsOnAir);
        UpdateViewers(ent);
    }

    private void UpdateViewers(Entity<NanoPartyTelevisionComponent> ent)
    {
        EntityUid? camera = null;
        if (ent.Comp.On && TryGetShow(out var show) && show.Comp.Stage != NanoPartyStage.Off)
            camera = GetEntity(GetChannelCamera(show.Comp, ent.Comp.Channel));

        foreach (var key in _viewers.Keys.Where(key => key.Television == ent.Owner).ToArray())
        {
            SetView(key, camera);
        }
    }

    private void SetView((EntityUid Television, ICommonSession Session) key, EntityUid? camera)
    {
        var old = _viewers.GetValueOrDefault(key);
        if (old == camera)
            return;

        _viewers[key] = camera;

        if (old is { } previous
            && Exists(previous)
            && !_viewers.Any(viewer => viewer.Key.Session == key.Session && viewer.Value == previous))
        {
            _viewSubscriber.RemoveViewSubscriber(previous, key.Session);
        }

        if (camera is { } next && Exists(next))
            _viewSubscriber.AddViewSubscriber(next, key.Session);
    }

    public void Say(ProtoId<LocalizedDatasetPrototype> lines, params (string, object)[] args)
    {
        if (!TryGetShow(out var show))
            return;

        var line = Loc.GetString(_random.Pick(Prototypes.Index(lines).Values), args);
        show.Comp.HostLine = line;
        Dirty(show);

        var host = Loc.GetString("nanoparty-host");
        foreach (var television in GetListening())
        {
            Speak(television, line, host);
        }

        if (_arena is not { } arena)
            return;

        var wrapped = Loc.GetString("nanoparty-host-wrap", ("host", host), ("message", FormattedMessage.EscapeText(line)));
        _chatManager.ChatMessageToManyFiltered(
            Filter.BroadcastMap(arena.Comp2.MapId),
            ChatChannel.Local,
            line,
            wrapped,
            arena,
            false,
            true,
            null);
    }

    private void OnContestantSpoke(Entity<NanoPartyContestantComponent> ent, ref EntitySpokeEvent args)
    {
        if (GetContestant(ent) is not { } contestant)
            return;

        foreach (var television in GetListening())
        {
            Speak(television, args.Message, contestant.Name, true);
        }
    }

    private void Speak(Entity<NanoPartyTelevisionComponent> television, string line, string name, bool quiet = false)
    {
        var type = quiet || television.Comp.Volume < NanoPartyTelevisionComponent.MaxVolume / 2
            ? InGameICChatType.Whisper
            : InGameICChatType.Speak;
        _chat.TrySendInGameICMessage(
            television,
            line,
            type,
            ChatTransmitRange.GhostRangeLimit,
            hideLog: true,
            nameOverride: name,
            checkRadioPrefix: false,
            ignoreActionBlocker: true);
    }

    private List<Entity<NanoPartyTelevisionComponent>> GetListening()
    {
        var found = new List<Entity<NanoPartyTelevisionComponent>>();
        var query = EntityQueryEnumerator<NanoPartyTelevisionComponent>();
        while (query.MoveNext(out var uid, out var television))
        {
            if (television.On && television.Volume > 0 && Power.IsPowered(uid))
                found.Add((uid, television));
        }

        return found;
    }

    public void PlayEverywhere(SoundSpecifier sound)
    {
        if (_arena is { } arena)
            _audio.PlayGlobal(sound, Filter.BroadcastMap(arena.Comp2.MapId), true, AudioParams.Default.WithVolume(-4));

        foreach (var television in GetListening())
        {
            _audio.PlayPvs(sound, television, AudioParams.Default
                .WithVolume(-14 + television.Comp.Volume)
                .WithMaxDistance(8));
        }
    }
}
