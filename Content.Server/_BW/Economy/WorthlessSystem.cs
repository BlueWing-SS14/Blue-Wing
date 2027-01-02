using Content.Shared.Cargo;

namespace Content.Server._BW.Economy;

public sealed partial class WorthlessSystem : EntitySystem
{
    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<WorthlessComponent, PriceCalculationEvent>(OnPrice);
        SubscribeLocalEvent<EstimatedPriceCalculationEvent>(OnEstimatedPrice);
    }

    private void OnPrice(Entity<WorthlessComponent> ent, ref PriceCalculationEvent args)
    {
        args.Price = 0;
        args.Handled = true;
    }

    private void OnEstimatedPrice(ref EstimatedPriceCalculationEvent args)
    {
        if (!args.Prototype.HasComp<WorthlessComponent>(Factory))
            return;

        args.Price = 0;
        args.Handled = true;
    }
}
