using System.Numerics;
using Content.Client._BW.Terminal; // BW
using Content.Client.Stylesheets; // BW
using Content.Medical.Common.Body;
using Content.Medical.Shared.Body;
using Content.Medical.Shared.Inkymed;
using Content.Shared.Body;
using Content.Shared.Body.Components;
using Content.Shared.Body.Systems;
using Content.Shared.Damage.Prototypes;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Prototypes;

namespace Content.Client.HealthAnalyzer.UI;

public sealed partial class HealthAnalyzerControl
{
    private BodySystem _bodySystem = default!;
    private HeartRateSystem _heartRateSystem = default!;
    private CommonBodyPartSystem _part = default!;
    private static readonly ProtoId<OrganCategoryPrototype> HeartCategory = "Heart";
    private static readonly ProtoId<OrganCategoryPrototype> BrainCategory = "Brain";
    private static readonly ProtoId<DamageTypePrototype> AsphyxiationDamage = "Asphyxiation";

    private BrainSystem _brainSystem = default!;

    // BW start
    private ProtoId<PulseStatePrototype>? _pulse;

    /// <summary>
    /// Shows the heart rate next to the patient's name, whichever page is open.
    /// </summary>
    private void PopulatePulse(EntityUid target, bool humanoid)
    {
        var heart = GetHeart(target);
        PulseView.Visible = heart != null || humanoid;
        if (!PulseView.Visible)
            return;

        var state = heart == null ? HeartState.Stopped : _heartRateSystem.GetState(heart);
        BpmLabel.Text = heart == null
            ? Loc.GetString("health-analyzer-window-entity-unknown-value-text")
            : state == HeartState.Stopped
                ? Loc.GetString("health-analyzer-window-entity-bpm-stopped-text")
                : Loc.GetString("health-analyzer-window-entity-bpm-value-text", ("bpm", MathF.Round(heart.CurrentRate)));

        var color = state switch
        {
            HeartState.Stopped => TerminalPalette.Red,
            HeartState.Fibrillating => TerminalPalette.Amber,
            _ => DevicePalettes.Phosphor,
        };
        BpmLabel.FontColorOverride = color;
        PulseTexture.DisplayRect.Modulate = color;

        // Setting the same animation again would restart it on every scan.
        var pulse = HeartRateSystem.GetPulseState(heart == null || state == HeartState.Stopped ? 0f : heart.CurrentRate);
        if (_pulse == pulse)
            return;

        _pulse = pulse;
        PulseTexture.DisplayRect.TextureScale = new Vector2(3f);
        PulseTexture.SetFromSpriteSpecifier(_prototypes.Index(pulse).Sprite);
    }

    private HeartComponent? GetHeart(EntityUid target)
    {
        return _bodySystem.GetOrgan(target, HeartCategory) is { } uid
            ? _entityManager.GetComponentOrNull<HeartComponent>(uid)
            : null;
    }

    /// <summary>
    /// A line of the readout, with the warning colours of the markup moved over to the ones of the screen.
    /// </summary>
    private static RichTextLabel CreateReadout(string markup)
    {
        return new TerminalText
        {
            TextColor = DevicePalettes.Text,
            Text = markup,
            Margin = new Thickness(0, 4),
        };
    }
    // BW end

    private void PopulateHeartConditions(EntityUid target, string identity)
    {
        // BW start
        if (GetHeart(target) is not { } heart)
            return;

        switch (_heartRateSystem.GetState(heart))
        {
            case HeartState.Stopped:
                ConditionsListContainer.AddChild(CreateReadout(Loc.GetString("condition-heart-stopped", ("entity", identity))));
                break;
            case HeartState.Fibrillating:
                ConditionsListContainer.AddChild(CreateReadout(Loc.GetString("condition-heart-fibrillating", ("entity", identity))));
                break;
        }
        // BW end
    }

    private void PopulateAirSaturationConditions(EntityUid target)
    {
        var uid = _bodySystem.GetOrgan(target, BrainCategory);
        if (uid is { } brain
            && _entityManager.TryGetComponent<BrainComponent>(brain, out var brainComp))
        {
            var oxyLvl = _brainSystem.GetOxygenLevel(brainComp);
            if (oxyLvl is not BrainOxygen.Stable)
                ConditionsListContainer.AddChild(CreateReadout(Loc.GetString($"condition-brain-oxygen-{oxyLvl}"))); // BW
        }

        if (_damageable.GetAllDamage(target).DamageDict.TryGetValue(AsphyxiationDamage, out var asphyxiationDamage)
            && asphyxiationDamage > 75) // i mean
        { // since apstrimyyyy asphyxation and bloodloss are no longer displayed via health analyzer
            ConditionsListContainer.AddChild(CreateReadout(Loc.GetString("condition-body-asphyxiation-severe"))); // BW
        }
    }
}
