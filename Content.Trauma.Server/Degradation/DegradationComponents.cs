// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Shared.Destructible.Thresholds;
using Content.Shared.EntityTable.EntitySelectors;
using Robust.Shared.Audio;
using Robust.Shared.Map;

namespace Content.Trauma.Server.Degradation;

/// <summary>
/// Makes random crew members jam the bolts of airlocks they open.
/// </summary>
[RegisterComponent, Access(typeof(AirlockFailureRule))]
public sealed partial class AirlockFailureRuleComponent : Component
{
    [DataField]
    public MinMax Count = new(1, 5);
}

/// <summary>
/// Someone who will bolt open airlocks they use until they run out of charges.
/// </summary>
[RegisterComponent, Access(typeof(AirlockFailureRule))]
public sealed partial class AirlockFailerComponent : Component
{
    [DataField]
    public int Charges;

    [DataField]
    public float Chance = 0.33f;
}

/// <summary>
/// Breaks random lit tubes around the station.
/// </summary>
[RegisterComponent, Access(typeof(LightFailureRule))]
public sealed partial class LightFailureRuleComponent : Component
{
    [DataField]
    public MinMax Count = new(10, 15);
}

/// <summary>
/// Spawns things out of random vents while the rule is active.
/// </summary>
[RegisterComponent, Access(typeof(VentSwarmRule))]
public sealed partial class VentSwarmRuleComponent : Component
{
    [DataField(required: true)]
    public EntityTableSelector Table = default!;

    [DataField]
    public TimeSpan MaxDelay = TimeSpan.FromMinutes(2.5);

    [ViewVariables]
    public readonly List<(TimeSpan Time, EntProtoId Id, EntityCoordinates Coords)> Spawns = new();
}

/// <summary>
/// Plays a distorted message to the station and corrupts the next few announcements from its communications consoles.
/// </summary>
[RegisterComponent, Access(typeof(AnnouncementFailureRule))]
public sealed partial class AnnouncementFailureRuleComponent : Component
{
    [DataField]
    public int Corrupted = 2;
}

/// <summary>
/// Station whose next communications console announcements get replaced.
/// </summary>
[RegisterComponent, Access(typeof(AnnouncementFailureRule))]
public sealed partial class CorruptedAnnouncementsComponent : Component
{
    [DataField]
    public int Remaining;
}

/// <summary>
/// Jerks the station around, throwing everyone who isn't buckled down.
/// </summary>
[RegisterComponent, Access(typeof(TurbulenceRule)), AutoGenerateComponentPause]
public sealed partial class TurbulenceRuleComponent : Component
{
    [DataField]
    public MinMax Jerks = new(3, 5);

    [DataField]
    public TimeSpan MinDelay = TimeSpan.FromSeconds(2.5);

    [DataField]
    public TimeSpan MaxDelay = TimeSpan.FromSeconds(7);

    [DataField]
    public TimeSpan StunTime = TimeSpan.FromSeconds(3);

    [DataField]
    public float ThrowDistance = 15f;

    [DataField]
    public float ThrowSpeed = 10f;

    [DataField]
    public LocId Announcement = "degradation-turbulence-announcement";

    [DataField]
    public SoundSpecifier Sound = new SoundPathSpecifier("/Audio/Announcements/attention.ogg");

    [ViewVariables]
    public EntityUid? Station;

    [ViewVariables]
    public int JerksLeft;

    [DataField, AutoPausedField]
    public TimeSpan NextJerk;
}

/// <summary>
/// Discharges a gravity generator. It recharges on its own.
/// </summary>
[RegisterComponent, Access(typeof(GravityFailureRule))]
public sealed partial class GravityFailureRuleComponent : Component;

/// <summary>
/// Makes a random telecommunication server distort the radio until someone repairs it.
/// </summary>
[RegisterComponent, Access(typeof(TelecomsFailureRule))]
public sealed partial class TelecomsFailureRuleComponent : Component;

/// <summary>
/// A telecommunication server that distorts messages on its channels, unless a working one serves them too.
/// </summary>
[RegisterComponent, Access(typeof(TelecomsFailureRule))]
public sealed partial class FaultyTelecomServerComponent : Component
{
    [DataField]
    public TimeSpan RepairDelay = TimeSpan.FromSeconds(10);

    [DataField]
    public float Distortion = 0.5f;
}
