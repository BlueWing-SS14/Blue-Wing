using Robust.Client.Player;
using Robust.Shared.Enums;

namespace Content.Trauma.Client._BW.Mood;

public sealed partial class MoodOverlay : Overlay
{
    private static readonly ProtoId<ShaderPrototype> Shader = "Mood";
    private static readonly Vector3 GloomTint = new(0.84f, 0.91f, 1f);
    private static readonly Vector3 JoyTint = new(1.05f, 1.01f, 0.94f);

    private const float GloomDesaturation = 0.7f;
    private const float GloomVignette = 0.6f;
    private const float JoySaturation = 0.25f;
    private const float Threshold = 0.01f;

    [Dependency] private IEntityManager _ent = default!;
    [Dependency] private IPlayerManager _player = default!;
    [Dependency] private IPrototypeManager _proto = default!;

    private readonly ShaderInstance _shader;

    public float Mood;

    public override OverlaySpace Space => OverlaySpace.WorldSpace;
    public override bool RequestScreenTexture => true;

    public MoodOverlay()
    {
        IoCManager.InjectDependencies(this);
        _shader = _proto.Index(Shader).InstanceUnique();
    }

    protected override bool BeforeDraw(in OverlayDrawArgs args)
    {
        return MathF.Abs(Mood) > Threshold &&
               _ent.TryGetComponent<EyeComponent>(_player.LocalEntity, out var eye) &&
               args.Viewport.Eye == eye.Eye;
    }

    protected override void Draw(in OverlayDrawArgs args)
    {
        if (ScreenTexture == null)
            return;

        var gloom = MathF.Max(-Mood, 0f);
        var joy = MathF.Max(Mood, 0f);

        _shader.SetParameter("SCREEN_TEXTURE", ScreenTexture);
        _shader.SetParameter("saturation", 1f - GloomDesaturation * gloom + JoySaturation * joy);
        _shader.SetParameter("vignette", GloomVignette * gloom);
        _shader.SetParameter("tint", Vector3.Lerp(Vector3.One, gloom > 0f ? GloomTint : JoyTint, gloom + joy));

        var handle = args.WorldHandle;
        handle.UseShader(_shader);
        handle.DrawRect(args.WorldBounds, Color.White);
        handle.UseShader(null);
    }
}
