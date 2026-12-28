using Content.Shared.EntityEffects;

namespace Content.Trauma.Shared._BW.Mood;

public sealed partial class AddMoodEffect : EntityEffectBase<AddMoodEffect>
{
    [DataField(required: true)]
    public ProtoId<MoodEffectPrototype> Effect;

    public override string EntityEffectGuidebookText(IPrototypeManager prototype, IEntitySystemManager entSys)
    {
        var positive = prototype.Index(Effect).Change >= 0;
        return Loc.GetString("entity-effect-guidebook-mood", ("chance", Probability), ("positive", positive));
    }
}

public sealed partial class AddMoodEffectSystem : EntityEffectSystem<MoodComponent, AddMoodEffect>
{
    [Dependency] private MoodSystem _mood = default!;

    protected override void Effect(Entity<MoodComponent> ent, ref EntityEffectEvent<AddMoodEffect> args)
    {
        _mood.AddEffect(ent.AsNullable(), args.Effect.Effect);
    }
}
