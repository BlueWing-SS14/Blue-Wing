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
        var active = ent.Comp.Active;
        ent.Comp.Active = false;
        // without power the charge stays at zero, so the update loop would never do this
        if (TryComp<ApcPowerReceiverComponent>(ent, out var receiver))
            UpdateState((ent, ent.Comp, receiver));

        if (!active)
            return;

        var ev = new ChargedMachineDeactivatedEvent();
        RaiseLocalEvent(ent, ref ev);
    }
}
