using System.Numerics;
using Content.Shared.CCVar;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Shared.Graphics;
using Robust.Shared.Configuration;
using Robust.Shared.Prototypes;
using Robust.Shared.Timing;

namespace Content.Client._BW.NanoParty;

public sealed partial class BroadcastTube : Control
{
    private static readonly ProtoId<ShaderPrototype> Shader = "BWBroadcastTube";
    private const float WarmUp = 0.35f;

    [Dependency] private IClyde _clyde = default!;
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IPrototypeManager _prototypes = default!;

    private readonly ShaderInstance _shader;
    private IRenderTexture? _target;
    private float _lit;

    public bool On { get; set; } = true;

    public event Action? OnPrepare;

    public BroadcastTube()
    {
        IoCManager.InjectDependencies(this);
        _shader = _prototypes.Index(Shader).InstanceUnique();
        MouseFilter = MouseFilterMode.Ignore;
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        var goal = On ? 1f : 0f;
        var step = _config.GetCVar(CCVars.ReducedMotion) ? 1f : Math.Min(args.DeltaSeconds, 0.05f) / WarmUp;
        _lit = _lit < goal ? Math.Min(goal, _lit + step) : Math.Max(goal, _lit - step);
    }

    protected override void Draw(IRenderHandle renderHandle)
    {
        if (PixelWidth <= 0 || PixelHeight <= 0)
            return;

        if (_target == null || _target.Size != PixelSize)
        {
            _target?.Dispose();
            _target = _clyde.CreateRenderTarget(
                PixelSize,
                new RenderTargetFormatParameters(RenderTargetColorFormat.Rgba8Srgb),
                new TextureSampleParameters { Filter = true },
                nameof(BroadcastTube));
        }

        var handle = renderHandle.DrawingHandleScreen;
        if (_lit > 0)
        {
            OnPrepare?.Invoke();
            renderHandle.RenderInRenderTarget(_target, () =>
            {
                handle.SetTransform(Matrix3x2.Identity);
                renderHandle.SetScissor(null);
                foreach (var child in Children)
                {
                    UserInterfaceManager.RenderControl(renderHandle, child, child.PixelPosition);
                }
            }, Color.Black);
        }

        _shader.SetParameter("pixels", (Vector2) PixelSize);
        _shader.SetParameter("motion", _config.GetCVar(CCVars.ReducedMotion) ? 0f : 1f);
        _shader.SetParameter("lit", _lit);
        handle.UseShader(_shader);
        handle.DrawTextureRect(_target.Texture, PixelSizeBox);
        handle.UseShader(null);
    }

    protected override void RenderChildOverride(ref ControlRenderArguments args, int childIndex, Vector2i position)
    {
    }

    protected override void ExitedTree()
    {
        base.ExitedTree();
        _target?.Dispose();
        _target = null;
    }
}
