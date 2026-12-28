namespace Content.Trauma.Shared._BW.Mood;

[RegisterComponent]
public sealed partial class MoodItemComponent : Component
{
    [DataField]
    public ProtoId<MoodEffectPrototype>? Eaten;

    [DataField]
    public ProtoId<MoodEffectPrototype>? Used;
}
