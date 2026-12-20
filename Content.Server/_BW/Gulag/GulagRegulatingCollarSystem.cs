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
using Robust.Shared.Audio.Systems;
using Robust.Shared.Localization;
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
    [Dependency] private MobStateSystem _mobState = default!;
    [Dependency] private SharedAudioSystem _audio = default!;
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private SharedTransformSystem _transform = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<GulagRegulatingCollarComponent, ComponentShutdown>(OnCollarShutdown);
        SubscribeLocalEvent<HumanoidProfileComponent, DamageChangedEvent>(OnHumanoidDamaged, after: [typeof(MobThresholdSystem)]);
        SubscribeLocalEvent<HumanoidProfileComponent, MobStateChangedEvent>(OnHumanoidMobStateChanged);
        SubscribeLocalEvent<HumanoidProfileComponent, GulagChatMessageAttemptEvent>(OnChatMessageAttempt);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var now = _timing.CurTime;
        var query = EntityQueryEnumerator<GulagRegulatingCollarComponent>();
        while (query.MoveNext(out var uid, out var comp))
        {
            if (comp.PendingLiquidationWearer is not { } wearer)
                continue;

            if (TerminatingOrDeleted(uid) ||
                TerminatingOrDeleted(wearer) ||
                !TryGetWornCollar(wearer, out var wornCollar) ||
                wornCollar.Owner != uid)
            {
                ClearPendingLiquidation(comp);
                comp.LiquidationTriggered = false;
                continue;
            }

            if (comp.BeepsRemaining > 0 && now >= comp.NextBeepTime)
            {
                var interval = comp.BeepInterval < TimeSpan.Zero ? TimeSpan.Zero : comp.BeepInterval;
                comp.BeepsRemaining--;
                comp.NextBeepTime = now + interval;
                _audio.PlayPvs(comp.BeepSound, uid);
            }

            if (now >= comp.LiquidationTime)
                DoLiquidation(wearer, (uid, comp));
        }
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
        if (!_mobState.IsAlive(wearer) ||
            !TryGetWornCollar(wearer, out var collar) ||
            collar.Comp.LiquidationTriggered)
        {
            return false;
        }

        return TryPunishChatMessage(wearer, collar);
    }

    private bool TryPunishChatMessage(EntityUid wearer, Entity<GulagRegulatingCollarComponent> collar)
    {
        if (collar.Comp.LiquidationTriggered || _timing.CurTime < collar.Comp.NextChatPunishment)
            return false;

        var cooldown = collar.Comp.ChatPunishmentCooldown < TimeSpan.Zero
            ? TimeSpan.Zero
            : collar.Comp.ChatPunishmentCooldown;
        collar.Comp.NextChatPunishment = _timing.CurTime + cooldown;
        ShockWearer(wearer, collar);
        Speak(collar, collar.Comp.SpeechPunishmentMessage);
        return true;
    }

    private void OnCollarShutdown(Entity<GulagRegulatingCollarComponent> ent, ref ComponentShutdown args)
    {
        ClearPendingLiquidation(ent.Comp);
    }

    // Note: Damage/mob-state handlers intentionally rely on args.Origin directly.
    // HitscanBasicDamageSystem passes the Gun entity and ExplosionSystem passes null;
    // resolving Gun -> ParentUid could misattribute remote, carried, or non-shooter triggers.
    private void OnHumanoidDamaged(EntityUid uid, HumanoidProfileComponent component, ref DamageChangedEvent args)
    {
        if (!args.DamageIncreased ||
            _mobState.IsDead(uid) ||
            args.Origin is not { } user ||
            user == uid ||
            _mobState.IsDead(user) ||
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
            _mobState.IsDead(user) ||
            !TryGetWornCollar(user, out var collar))
        {
            return;
        }

        TryLiquidate(user, collar);
    }

    private void OnChatMessageAttempt(Entity<HumanoidProfileComponent> ent, ref GulagChatMessageAttemptEvent args)
    {
        if (args.IsInGameOoc || !_mobState.IsAlive(ent.Owner))
            return;

        if (!TryGetWornCollar(ent.Owner, out var collar) || collar.Comp.LiquidationTriggered)
            return;

        TryPunishChatMessage(ent.Owner, collar);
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
        if (!collar.Comp.LiquidationSentenceApplied &&
            _gulag.TryExtendSentence(wearer, collar.Comp.LiquidationSentenceExtension))
        {
            collar.Comp.LiquidationSentenceApplied = true;
        }

        var beepCount = Math.Max(0, collar.Comp.BeepCount);
        var beepInterval = collar.Comp.BeepInterval < TimeSpan.Zero ? TimeSpan.Zero : collar.Comp.BeepInterval;
        var now = _timing.CurTime;

        collar.Comp.PendingLiquidationWearer = wearer;
        collar.Comp.BeepsRemaining = beepCount;
        collar.Comp.NextBeepTime = now;
        collar.Comp.LiquidationTime = now + TimeSpan.FromTicks(beepInterval.Ticks * beepCount);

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

    private static void ClearPendingLiquidation(GulagRegulatingCollarComponent comp)
    {
        comp.PendingLiquidationWearer = null;
        comp.BeepsRemaining = 0;
    }

    private void DoLiquidation(EntityUid wearer, Entity<GulagRegulatingCollarComponent> collar)
    {
        ClearPendingLiquidation(collar.Comp);

        if (TerminatingOrDeleted(wearer) || TerminatingOrDeleted(collar.Owner))
            return;

        if (!TryGetWornCollar(wearer, out var wornCollar) || wornCollar.Owner != collar.Owner)
        {
            collar.Comp.LiquidationTriggered = false;
            return;
        }

        Spawn(collar.Comp.LiquidationEffect, _transform.GetMapCoordinates(wearer));
        // Do not reset LiquidationTriggered when TryDecapitate fails; otherwise non-decapitable
        // or headless wearers repeatedly re-trigger +24h sentence extensions and effects.
        _body.TryDecapitate(wearer);
    }
}
