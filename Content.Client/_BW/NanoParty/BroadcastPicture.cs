using System.Numerics;
using Content.Shared._BW.NanoParty;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Shared.Graphics;
using Robust.Shared.Map;

namespace Content.Client._BW.NanoParty;

public sealed partial class BroadcastPicture : Control
{
    private static readonly Vector2i ViewSize = new(640, 480);

    [Dependency] private IClyde _clyde = default!;
    [Dependency] private IEntityManager _entities = default!;

    private IClydeViewport? _viewport;
    private EntityUid? _camera;

    public bool HasPicture { get; private set; }

    public BroadcastPicture()
    {
        IoCManager.InjectDependencies(this);
        MouseFilter = MouseFilterMode.Ignore;
        RectClipContent = true;
    }

    public void SetCamera(EntityUid? camera)
    {
        if (camera is { } known && !_entities.HasComponent<EyeComponent>(known))
            camera = null;

        _camera = camera;
    }

    public void Prepare()
    {
        HasPicture = false;
        if (!VisibleInTree
            || _camera is not { } camera
            || !_entities.TryGetComponent<EyeComponent>(camera, out var eye)
            || eye.Eye is not { } view
            || view.Position.MapId == MapId.Nullspace)
        {
            return;
        }

        _viewport ??= _clyde.CreateViewport(ViewSize, new TextureSampleParameters { Filter = true }, nameof(BroadcastPicture));
        view.Zoom = new Vector2(_entities.GetComponentOrNull<NanoPartyCameraComponent>(camera)?.Zoom ?? 1);
        _viewport.Eye = view;
        _viewport.Render();
        HasPicture = true;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        if (!HasPicture || _viewport == null)
            return;

        var scale = Math.Max(PixelWidth / (float) ViewSize.X, PixelHeight / (float) ViewSize.Y);
        var size = (Vector2) ViewSize * scale;
        handle.DrawTextureRect(_viewport.RenderTarget.Texture, UIBox2.FromDimensions((PixelSize - size) / 2, size));
    }

    protected override void ExitedTree()
    {
        base.ExitedTree();
        _camera = null;
        _viewport?.Dispose();
        _viewport = null;
    }
}
