using Content.Shared.Alert;

namespace Content.Trauma.Shared._BW.Mood;

public abstract partial class MoodSystem : EntitySystem
{
    public const int WorstLevel = 1;
    public const int BadLevel = 3;
    public const int NeutralLevel = 5;
    public const int GoodLevel = 7;
    public const int BestLevel = 9;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<MoodComponent, ShowMoodAlertEvent>(OnShowMoodAlert);
    }

    public virtual void AddEffect(Entity<MoodComponent?> ent, ProtoId<MoodEffectPrototype> effect)
    {
    }

    protected virtual void ShowMood(Entity<MoodComponent> ent)
    {
    }

    private void OnShowMoodAlert(Entity<MoodComponent> ent, ref ShowMoodAlertEvent args)
    {
        if (args.Handled)
            return;

        args.Handled = true;
        ShowMood(ent);
    }
}

public sealed partial class ShowMoodAlertEvent : BaseAlertEvent;
