using Content.Server._BW.Gulag;
using Content.Server._BW.Gulag.Components;
using Content.Shared.EntityEffects;
using Content.Shared.EntityEffects.Effects.Smite;
using Content.Shared.Humanoid;
using Content.Shared.Inventory;

namespace Content.Server.EntityEffects.Effects.Smite;

public sealed partial class GoodBoyCollarEntityEffectSystem : EntityEffectSystem<HumanoidProfileComponent, GoodBoyCollarEntityEffect>
{
    [Dependency] private GulagSystem _gulag = default!;
    [Dependency] private GulagRegulatingCollarSystem _regulatingCollar = default!;

    protected override void Effect(Entity<HumanoidProfileComponent> entity, ref EntityEffectEvent<GoodBoyCollarEntityEffect> args)
    {
        if (!HasComp<InventoryComponent>(entity.Owner) ||
            HasComp<GulagBoundComponent>(entity.Owner))
        {
            return;
        }

        if (_regulatingCollar.TryGetWornCollar(entity.Owner, out var collar) &&
            (collar.Comp.HarmSentenceExtension > TimeSpan.Zero ||
             collar.Comp.LiquidationSentenceExtension > TimeSpan.Zero))
        {
            return;
        }

        _gulag.TryEquipGoodBoyCollar(entity.Owner, replaceExisting: true);
    }
}
