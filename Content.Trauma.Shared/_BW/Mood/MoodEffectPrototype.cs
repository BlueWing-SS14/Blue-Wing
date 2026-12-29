namespace Content.Trauma.Shared._BW.Mood;

[Prototype]
public sealed partial class MoodEffectPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public LocId Description;

    [DataField(required: true)]
    public float Change;

    [DataField]
    public TimeSpan Duration = TimeSpan.FromMinutes(5);
}
