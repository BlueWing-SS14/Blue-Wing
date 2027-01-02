using Content.Shared._BW.Kitchen;
using Content.Shared.Tag;
using Robust.Shared.Prototypes;

namespace Content.Server.Kitchen.EntitySystems;

public sealed partial class MicrowaveSystem
{
    private static readonly ProtoId<TagPrototype> MeatTag = "Meat";

    private string GetIngredientId(EntityUid item, string prototype)
    {
        return TryComp<IngredientSubstituteComponent>(item, out var substitute) ? substitute.Replaces : prototype;
    }

    private MealMeat GetMeat(EntityUid item)
    {
        if (HasComp<IngredientSubstituteComponent>(item))
            return MealMeat.Synthetic;

        return _tag.HasTag(item, MeatTag) ? MealMeat.Real : MealMeat.None;
    }
}
