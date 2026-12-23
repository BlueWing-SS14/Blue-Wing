using Content.Inky.Common.CCVar;
using Content.Goobstation.Common.Body.Components;
using Content.Medical.Common.Body;
using Content.Inky.Common.Medical;
using Content.Shared._Inky;
using Content.Shared.Alert;
using Content.Shared.Atmos;
using Content.Shared.Body.Components;
using Content.Shared.Body.Events;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.EntityEffects.Effects.Body;
using Content.Shared.Metabolism;
using Content.Shared.Rejuvenate;
using Robust.Shared.Prototypes;

namespace Content.Shared.Body.Systems;

public sealed partial class BrainSystem
{
    private static readonly TimeSpan UpdateInterval = TimeSpan.FromSeconds(4); // full cycle of inhaling/exhaling is 4 seconds so...
    private static readonly ProtoId<MetabolismStagePrototype> RespirationStage = new("Respiration");
    private TimeSpan _nextUpdate;
    private bool _spo2Enabled;

    private void InitializeInky()
    {
        _nextUpdate = _timing.CurTime + UpdateInterval;
        _cfg.OnValueChanged(InkyCVars.ComplexRespiratorEnabled, enabled => _spo2Enabled = enabled, true);
        SubscribeLocalEvent<LobotomisedComponent, MapInitEvent>((ent, ref args) => UpdateBrainAlert(ent.Owner, brain => brain.LobotomyAlert, true));
        SubscribeLocalEvent<LobotomisedComponent, ComponentShutdown>((ent, ref args) => UpdateBrainAlert(ent.Owner, brain => brain.LobotomyAlert, false));

        SubscribeLocalEvent<BodyComponent, SaturateBrainEvent>(_body.RelayEvent);
        SubscribeLocalEvent<BrainComponent, BodyRelayedEvent<SaturateBrainEvent>>(OnSaturateBrain);
        SubscribeLocalEvent<BrainComponent, RejuvenateEvent>(OnRejuv);
        SubscribeLocalEvent<BrainComponent, SetBrainAirConsumptionEvent>(OnSetAirConsumption);
    }

    private void OnRejuv(Entity<BrainComponent> ent, ref RejuvenateEvent ev)
    {
        ent.Comp.AirSaturation = 1f;
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        if (!_spo2Enabled)
            return;

        if (_timing.CurTime < _nextUpdate)
            return;

        _nextUpdate = _timing.CurTime + UpdateInterval;

        var eqe = EntityQueryEnumerator<BrainComponent>();
        while (eqe.MoveNext(out var uid, out var brain))
        {
            var target = _organQ.TryComp(uid, out var organ) ? organ.Body ?? uid : uid;
            if (HasComp<BreathingImmunityComponent>(target) || HasComp<SpecialBreathingImmunityComponent>(target))
                continue;

            SetAirSaturation(uid, brain, brain.AirSaturation - brain.AirConsumption);
        }
    }

    private void OnSaturateBrain(Entity<BrainComponent> ent, ref BodyRelayedEvent<SaturateBrainEvent> args)
    {
        if (!TryComp<MetabolizerComponent>(args.Args.Lung, out var metabolizer)
            || !TryComp<LungComponent>(args.Args.Lung, out var lung))
            return;

        var saturation = GetSaturation(args.Args.Gas, (args.Args.Lung, metabolizer)) * lung.AirSaturationGain;
        if (saturation == 0f)
            return;

        SetAirSaturation(ent.Owner, ent.Comp, ent.Comp.AirSaturation + saturation);
    }

    private float GetSaturation(GasMixture gas, Entity<MetabolizerComponent> lung)
    {
        var saturation = 0f;
        foreach (var gasId in Enum.GetValues<Gas>())
        {
            var moths = gas[(int) gasId];
            if (moths <= 0f)
                continue;

            var atmosreagent = _ilya.GasReagents[(int) gasId];
            if (atmosreagent is null)
                continue;

            // atmos gases are reagents
            var reagent = ProtoMan.Index<ReagentPrototype>(atmosreagent);
            if (reagent.Metabolisms == null)
                continue;

            if (reagent.Metabolisms.Metabolisms.TryGetValue(RespirationStage, out var entry) != true)
                continue;

            var ammount = MathF.Min(moths * Atmospherics.BreathMolesToReagentMultiplier, 15f);

            // due to gasses being reagent-bs^2, the reagents have oxygenate property (aka nitrogen)
            if (entry.Effects is null)
                continue;

            foreach (var effect in entry.Effects)
            {
                if (effect is Oxygenate oxygenate && _entcond.TryConditions(lung, oxygenate.Conditions))
                    saturation += oxygenate.Factor * ammount;
            }
        }

        return saturation;
    }

    public BrainOxygen GetOxygenLevel(BrainComponent brain)
    {
        return brain.AirSaturation switch
        {
            > 0.96f => BrainOxygen.Stable,
            > 0.90f => BrainOxygen.Unstable,
            > 0.80f => BrainOxygen.Dangerous,
            > 0.60f => BrainOxygen.Critical,
            _ => BrainOxygen.Fatal,
        };
    }

    private void SetAirSaturation(EntityUid uid, BrainComponent brain, float saturation)
    {
        var oldLvl = GetOxygenLevel(brain);
        brain.AirSaturation = Math.Clamp(saturation, 0f, 1f);
        Dirty(uid, brain);

        var newLvl = GetOxygenLevel(brain);
        if (newLvl == oldLvl)
            return;

        var ev = new BrainOxygenLevelChangedEvent(uid, brain, oldLvl, newLvl);
        RaiseLocalEvent(uid, ref ev);
    }

    private void OnSetAirConsumption(Entity<BrainComponent> brain, ref SetBrainAirConsumptionEvent args)
    {
        brain.Comp.AirConsumption = args.AirConsumption;
        Dirty(brain);
    }

    # region statuses
    private void UpdateBrainAlert(
        EntityUid uid,
        Func<BrainComponent, ProtoId<AlertPrototype>?> getAlert,
        bool enabled)
    {
        if (!_organQ.TryComp(uid, out var organ)
            || organ.Body is not { } body
            || !_brainQ.TryComp(uid, out var brain)
            || getAlert(brain) is not { } alert)
            return;

        if (enabled)
            _alerts.ShowAlert(body, alert);
        else
            _alerts.ClearAlert(body, alert);
    }
    #endregion
}
