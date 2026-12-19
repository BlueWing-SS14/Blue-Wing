using Content.Server._BW.Gulag.Components;
using Content.Server.Chat.Systems;
using Content.Server.Electrocution;
using Content.Shared.Body;
using Content.Shared.Chat;
using Content.Shared.Damage.Systems;
using Content.Shared.Humanoid;
using Content.Shared.Inventory;
using Content.Shared.Mobs;
using Content.Shared.Mobs.Systems;
using Robust.Shared.Audio;
using Robust.Shared.Audio.Systems;
using Robust.Shared.Localization;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Server._BW.Gulag;

public sealed partial class GulagRegulatingCollarSystem : EntitySystem
{
    public const string NeckSlot = "neck";

    [Dependency] private BodySystem _body = default!;
    [Dependency] private ChatSystem _chat = default!;
    [Dependency] private ElectrocutionSystem _electrocution = default!;
    [Dependency] private GulagSystem _gulag = default!;
    [Dependency] private InventorySystem _inventory = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<HumanoidProfileComponent, DamageChangedEvent>(OnHumanoidDamaged, after: [typeof(MobThresholdSystem)]);
        SubscribeLocalEvent<HumanoidProfileComponent, MobStateChangedEvent>(OnHumanoidMobStateChanged);
        SubscribeLocalEvent<HumanoidProfileComponent, GulagChatMessageAttemptEvent>(OnChatMessageAttempt);
    }

    public bool TryGetWornCollar(EntityUid wearer, out Entity<GulagRegulatingCollarComponent> collar)
    {
        collar = default;

        if (!_inventory.TryGetSlotEntity(wearer, NeckSlot, out var collarUid) ||
            !TryComp(collarUid.Value, out GulagRegulatingCollarComponent? collarComponent))
        {
            return false;
        }

        collar = (collarUid.Value, collarComponent);
        return true;
    }

    public bool IsWearingRegulatingCollar(EntityUid wearer)
    {
        return TryGetWornCollar(wearer, out _);
    }

    public bool HasSentencePenalty(Entity<GulagRegulatingCollarComponent> collar)
    {
        return collar.Comp.HarmSentenceExtension > TimeSpan.Zero ||
               collar.Comp.LiquidationSentenceExtension > TimeSpan.Zero;
    }

    public bool HasTriggeredPenaltyLiquidation(EntityUid wearer)
    {
        return TryGetWornCollar(wearer, out var collar) &&
               HasSentencePenalty(collar) &&
               collar.Comp.LiquidationTriggered;
    }

    public bool RemoveWornCollar(EntityUid wearer)
    {
        if (!TryGetWornCollar(wearer, out var collar))
            return false;

        _inventory.TryUnequip(wearer, wearer, NeckSlot, silent: true, force: true);
        QueueDel(collar.Owner);
        return true;
    }

    public bool TryPunishChatMessage(EntityUid wearer)
    {
        if (!TryGetWornCollar(wearer, out var collar) ||
            collar.Comp.LiquidationTriggered)
        {
            return false;
        }

        ShockWearer(wearer, collar);
        Speak(collar, collar.Comp.SpeechPunishmentMessage);
        return true;
    }

    private void OnHumanoidDamaged(EntityUid uid, HumanoidProfileComponent component, ref DamageChangedEvent args)
    {
        if (!args.DamageIncreased ||
            args.Origin is not { } user ||
            user == uid ||
            !TryGetWornCollar(user, out var collar) ||
            collar.Comp.LiquidationTriggered)
        {
            return;
        }

        TryPunishHarm(user, collar);
    }

    private void OnHumanoidMobStateChanged(EntityUid uid, HumanoidProfileComponent component, ref MobStateChangedEvent args)
    {
        if (args.NewMobState < MobState.SoftCrit ||
            args.OldMobState >= args.NewMobState ||
            args.Origin is not { } user ||
            user == uid ||
            !TryGetWornCollar(user, out var collar))
        {
            return;
        }

        TryLiquidate(user, collar);
    }

    private void OnChatMessageAttempt(Entity<HumanoidProfileComponent> ent, ref GulagChatMessageAttemptEvent args)
    {
        if (TryPunishChatMessage(ent))
            args.Cancel();
    }

    private bool TryPunishHarm(EntityUid wearer, Entity<GulagRegulatingCollarComponent> collar)
    {
        if (collar.Comp.LiquidationTriggered)
            return false;

        if (!collar.Comp.WarnedForHarm)
        {
            collar.Comp.WarnedForHarm = true;
            collar.Comp.NextHarmPunishment = _timing.CurTime + collar.Comp.HarmCooldown;
            Speak(collar, collar.Comp.HarmWarningMessage);
            return true;
        }

        if (_timing.CurTime < collar.Comp.NextHarmPunishment)
            return false;

        collar.Comp.NextHarmPunishment = _timing.CurTime + collar.Comp.HarmCooldown;
        ShockWearer(wearer, collar);
        _gulag.TryExtendSentence(wearer, collar.Comp.HarmSentenceExtension);
        return true;
    }

    private bool TryLiquidate(EntityUid wearer, Entity<GulagRegulatingCollarComponent> collar)
    {
        if (collar.Comp.LiquidationTriggered)
            return false;

        collar.Comp.LiquidationTriggered = true;
        Speak(collar, collar.Comp.LiquidationMessage);
        _gulag.TryExtendSentence(wearer, collar.Comp.LiquidationSentenceExtension);

        var collarUid = collar.Owner;
        var beepSound = collar.Comp.BeepSound;
        var beepCount = collar.Comp.BeepCount;
        var beepInterval = collar.Comp.BeepInterval;
        var liquidationEffect = collar.Comp.LiquidationEffect;

        for (var i = 0; i < beepCount; i++)
        {
            var delay = TimeSpan.FromTicks(beepInterval.Ticks * i);
            Timer.Spawn(delay, () => TryPlayBeep(collarUid, beepSound));
        }

        Timer.Spawn(TimeSpan.FromTicks(beepInterval.Ticks * beepCount),
            () => DoLiquidation(wearer, collarUid, liquidationEffect));

        return true;
    }

    private void ShockWearer(EntityUid wearer, Entity<GulagRegulatingCollarComponent> collar)
    {
        _electrocution.TryDoElectrocution(
            wearer,
            collar.Owner,
            collar.Comp.ShockDamage,
            collar.Comp.ShockTime,
            true,
            ignoreInsulation: true);
    }

    private void Speak(Entity<GulagRegulatingCollarComponent> collar, LocId message)
    {
        _chat.TrySendInGameICMessage(
            collar.Owner,
            Loc.GetString(message),
            InGameICChatType.Speak,
            hideChat: true,
            checkRadioPrefix: false,
            ignoreActionBlocker: true);
    }

    private void TryPlayBeep(EntityUid collar, SoundSpecifier sound)
    {
        if (!Exists(collar))
            return;

        _audio.PlayPvs(sound, collar);
    }

    private void DoLiquidation(EntityUid wearer, EntityUid collarUid, EntProtoId liquidationEffect)
    {
        if (!Exists(wearer) || !Exists(collarUid))
            return;

        if (!TryGetWornCollar(wearer, out var wornCollar) || wornCollar.Owner != collarUid)
        {
            if (TryComp(collarUid, out GulagRegulatingCollarComponent? detached))
                detached.LiquidationTriggered = false;
            return;
        }

        Spawn(liquidationEffect, _transform.GetMapCoordinates(wearer));
        if (!_body.TryDecapitate(wearer))
            wornCollar.Comp.LiquidationTriggered = false;
    }
}
