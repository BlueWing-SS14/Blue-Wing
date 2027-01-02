// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Actions;
using Content.Shared.FixedPoint;
using Robust.Shared.Audio;

namespace Content.Trauma.Shared._BW.Felinid;

/// <summary>
/// Lets a mob cough up hairballs and eat <see cref="FelinidFoodComponent"/> straight from its hand to get another one.
/// </summary>
[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
public sealed partial class FelinidHairballComponent : Component
{
    [DataField]
    public EntProtoId Hairball = "Hairball";

    [DataField]
    public EntProtoId Action = "ActionFelinidHairball";

    [DataField, AutoNetworkedField]
    public EntityUid? ActionEntity;

    [DataField]
    public TimeSpan CoughTime = TimeSpan.FromSeconds(2.15);

    /// <summary>
    /// How much of the bloodstream's chemicals end up in the hairball.
    /// </summary>
    [DataField]
    public FixedPoint2 PurgeAmount = 20;

    [DataField]
    public SoundSpecifier CoughSound = new SoundPathSpecifier("/Audio/_BW/Voice/Felinid/hairball.ogg")
    {
        Params = AudioParams.Default.WithVariation(0.15f),
    };

    [DataField]
    public SoundSpecifier EatSound = new SoundPathSpecifier("/Audio/_Goobstation/Heretic/eatfood.ogg")
    {
        Params = AudioParams.Default.WithVariation(0.15f),
    };
}

public sealed partial class FelinidHairballActionEvent : InstantActionEvent;

public sealed partial class FelinidEatMouseActionEvent : InstantActionEvent;
