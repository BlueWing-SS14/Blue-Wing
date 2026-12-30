using Content.Shared._BW.NanoParty;
using Robust.Client.GameObjects;
using Robust.Client.Player;
using Robust.Shared.Timing;

namespace Content.Client._BW.NanoParty;

public sealed partial class NanoPartySystem : SharedNanoPartySystem
{
    [Dependency] private IGameTiming _timing = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private SpriteSystem _sprite = default!;

    public event Action? OnShowChanged;

    public override void Initialize()
    {
        base.Initialize();

        SubscribeLocalEvent<NanoPartyShowComponent, AfterAutoHandleStateEvent>(OnShowState);
        SubscribeLocalEvent<NanoPartyShowComponent, ComponentShutdown>(OnShowShutdown);
        SubscribeLocalEvent<NanoPartyTelevisionComponent, AfterAutoHandleStateEvent>(OnTelevisionState);
        SubscribeLocalEvent<NanoPartyTelevisionComponent, ComponentStartup>(OnTelevisionStartup);
        SubscribeLocalEvent<NanoPartyTelevisionComponent, AppearanceChangeEvent>(OnTelevisionAppearance);
    }

    private void OnShowState(Entity<NanoPartyShowComponent> ent, ref AfterAutoHandleStateEvent args)
    {
        OnShowChanged?.Invoke();
    }

    private void OnShowShutdown(Entity<NanoPartyShowComponent> ent, ref ComponentShutdown args)
    {
        OnShowChanged?.Invoke();
    }

    private void OnTelevisionState(Entity<NanoPartyTelevisionComponent> ent, ref AfterAutoHandleStateEvent args)
    {
        OnShowChanged?.Invoke();
    }

    private void OnTelevisionStartup(Entity<NanoPartyTelevisionComponent> ent, ref ComponentStartup args)
    {
        if (ent.Comp.Picture is not { } picture || !TryComp<SpriteComponent>(ent, out var sprite))
            return;

        var layer = _sprite.AddLayer((ent, sprite), picture);
        _sprite.LayerMapSet((ent, sprite), NanoPartyTelevisionVisuals.OnAir, layer);
        _sprite.LayerSetVisible((ent, sprite), layer, false);
        sprite.LayerSetShader(layer, "unshaded");
    }

    private void OnTelevisionAppearance(Entity<NanoPartyTelevisionComponent> ent, ref AppearanceChangeEvent args)
    {
        if (args.Sprite == null || !_sprite.LayerMapTryGet((ent, args.Sprite), NanoPartyTelevisionVisuals.OnAir, out var layer, false))
            return;

        var onAir = args.AppearanceData.TryGetValue(NanoPartyTelevisionVisuals.OnAir, out var value) && value is true;
        _sprite.LayerSetVisible((ent, args.Sprite), layer, onAir && Power.IsPowered(ent.Owner));
    }

    public NanoPartyShowComponent? GetShow()
    {
        return TryGetShow(out var show) && show.Comp.Stage != NanoPartyStage.Off ? show.Comp : null;
    }

    public string? GetLastWinner()
    {
        return TryGetShow(out var show) ? show.Comp.LastWinner : null;
    }

    public NanoPartyContestantInfo? GetLocalContestant(NanoPartyShowComponent show)
    {
        if (_player.LocalUser is not { } user)
            return null;

        foreach (var contestant in show.Contestants)
        {
            if (contestant.User == user)
                return contestant;
        }

        return null;
    }

    public TimeSpan GetTimeLeft(NanoPartyShowComponent show)
    {
        var left = show.StageEnd - _timing.CurTime;
        return left > TimeSpan.Zero ? left : TimeSpan.Zero;
    }
}
