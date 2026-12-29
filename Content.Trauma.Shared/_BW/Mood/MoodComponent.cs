namespace Content.Trauma.Shared._BW.Mood;

[RegisterComponent, NetworkedComponent, AutoGenerateComponentState]
[Access(typeof(MoodSystem))]
public sealed partial class MoodComponent : Component
{
    public override bool SendOnlyToOwner => true;

    [DataField, AutoNetworkedField]
    public int Level = MoodSystem.NeutralLevel;

    [DataField]
    public float BaseMood = 50f;

    [DataField]
    public List<float> LevelThresholds = new() { 15f, 25f, 35f, 45f, 56f, 66f, 76f, 86f };

    [ViewVariables]
    public Dictionary<ProtoId<MoodEffectPrototype>, TimeSpan> Effects = new();

    [ViewVariables]
    public List<ProtoId<MoodEffectPrototype>> Conditions = new();

    [ViewVariables]
    public TimeSpan NextUpdate;

    [ViewVariables]
    public TimeSpan? SleepStart;
}
