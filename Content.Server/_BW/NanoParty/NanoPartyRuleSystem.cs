using Robust.Shared.Audio.Systems;
using Robust.Shared.Random;
using Robust.Shared.Timing;

namespace Content.Server._BW.NanoParty;

public abstract partial class NanoPartyRuleSystem<T> : EntitySystem where T : IComponent
{
    [Dependency] protected IGameTiming Timing = default!;
    [Dependency] protected IRobustRandom Random = default!;
    [Dependency] protected NanoPartySystem Party = default!;
    [Dependency] protected SharedAudioSystem Audio = default!;
    [Dependency] protected SharedTransformSystem Xform = default!;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<T, NanoPartyTestBuiltEvent>(OnBuilt);
        SubscribeLocalEvent<T, NanoPartyTestStartedEvent>(OnStarted);
        SubscribeLocalEvent<T, NanoPartyTestEndedEvent>(OnEnded);
        SubscribeLocalEvent<T, NanoPartyContestantOutEvent>(OnOut);
    }

    private void OnBuilt(Entity<T> ent, ref NanoPartyTestBuiltEvent args)
    {
        Built((ent, ent.Comp, Comp<NanoPartyArenaComponent>(ent)), args.Contestants);
    }

    private void OnStarted(Entity<T> ent, ref NanoPartyTestStartedEvent args)
    {
        Started((ent, ent.Comp, Comp<NanoPartyArenaComponent>(ent)));
    }

    private void OnEnded(Entity<T> ent, ref NanoPartyTestEndedEvent args)
    {
        Ended((ent, ent.Comp, Comp<NanoPartyArenaComponent>(ent)));
    }

    private void OnOut(Entity<T> ent, ref NanoPartyContestantOutEvent args)
    {
        Out((ent, ent.Comp, Comp<NanoPartyArenaComponent>(ent)), args.Body);
    }

    public override void Update(float frameTime)
    {
        base.Update(frameTime);

        var query = EntityQueryEnumerator<T, NanoPartyArenaComponent>();
        while (query.MoveNext(out var uid, out var rule, out var arena))
        {
            if (arena.InPlay)
                Tick((uid, rule, arena), frameTime);
        }
    }

    protected virtual void Built(Entity<T, NanoPartyArenaComponent> ent, IReadOnlyList<EntityUid> contestants)
    {
    }

    protected virtual void Started(Entity<T, NanoPartyArenaComponent> ent)
    {
    }

    protected virtual void Ended(Entity<T, NanoPartyArenaComponent> ent)
    {
    }

    protected virtual void Tick(Entity<T, NanoPartyArenaComponent> ent, float frameTime)
    {
    }

    protected virtual void Out(Entity<T, NanoPartyArenaComponent> ent, EntityUid body)
    {
    }

    protected System.Numerics.Vector2 Where(EntityUid uid)
    {
        return Xform.GetWorldPosition(uid);
    }
}
