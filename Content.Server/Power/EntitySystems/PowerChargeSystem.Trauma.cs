// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Server.Power.Components;
using Content.Shared.Power;

namespace Content.Server.Power.EntitySystems;

public sealed partial class PowerChargeSystem
{
    /// <summary>
    /// Instantly drains a machine and stops it. It starts charging again if it's powered.
    /// </summary>
    public void Discharge(Entity<PowerChargeComponent?> ent)
    {
        if (!Resolve(ent, ref ent.Comp))
            return;

        ent.Comp.Charge = 0;
        ent.Comp.NeedUIUpdate = true;
        if (!ent.Comp.Active)
            return;

        ent.Comp.Active = false;
        var ev = new ChargedMachineDeactivatedEvent();
        RaiseLocalEvent(ent, ref ev);
    }
}
