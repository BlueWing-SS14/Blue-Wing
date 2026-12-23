// SPDX-License-Identifier: AGPL-3.0-or-later

namespace Content.Inky.Common.Medical;

[ByRefEvent]
public struct FindWorkingHeartEvent()
{
    public bool Found = false;

    /// <summary>
    /// Either or not do the special effects if the heart is not found
    /// i.e. bloodloss damage
    /// </summary>
    public bool DoEffects = true;
}

public readonly record struct UpdateBloodstreamOverlayEvent();
