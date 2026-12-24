// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.Stylesheets; // BW
using Content.Goobstation.Shared.GPS;
using Robust.Shared.Map;

namespace Content.Goobstation.Client.GPS;

[GenerateTypedNameReferences]
public sealed partial class CompassControl : LayoutContainer
{
    [Dependency] private IEyeManager _eyeManager = default!;

    private MapCoordinates _gpsCoordinates;
    private NetEntity? _trackedEntity;
    private List<GpsEntry> _gpsEntries = new();
    private float _zoom = 6f;

    private const float GridLinesPerMeter = 4f;
    private const int GridMetersPerZoom = 16; // GridMetersPerZoom * MaxZoom = 160, an actual maximum range of a compass
    private const float DotRadius = 2.5f;
    private const float SelectedDotRadius = 6f;
    private const float DistressDotRadius = 5f;

    private const float ScrollSensitivity = 8f;
    public float MinZoom = 1f;
    public float MaxZoom = 10f;

    private float GridLines => GridMetersPerZoom * _zoom;

    public CompassControl()
    {
        RobustXamlLoader.Load(this);
        IoCManager.InjectDependencies(this);

        MouseFilter = MouseFilterMode.Pass;
    }

    public void SetState(MapCoordinates gpsCoords, NetEntity? trackedEntity, List<GpsEntry> gpsEntries)
    {
        _trackedEntity = trackedEntity;
        _gpsEntries = gpsEntries;
        _gpsCoordinates = gpsCoords;
    }

    public void UpdatePosition(MapCoordinates gpsCoords)
    {
        _gpsCoordinates = gpsCoords;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var gridSize = Math.Min(PixelSize.X, PixelSize.Y) * 0.9f;
        var box = UIBox2.FromDimensions(Vector2.Zero, PixelSize);
        var center = box.Center;
        var halfSize = gridSize / 2;

        var gridTopLeft = center - new Vector2(halfSize, halfSize);
        var gridBottomRight = center + new Vector2(halfSize, halfSize);

        // Draw background
        handle.DrawRect(new UIBox2(gridTopLeft, gridBottomRight), DevicePalettes.Well);

        // Draw grid lines
        var cellStep = gridSize / GridLines * GridLinesPerMeter;
        for (var i = 0; i <= GridLines / GridLinesPerMeter; i++)
        {
            var verticalStart = gridTopLeft + new Vector2(i * cellStep, 0);
            var verticalEnd = verticalStart + new Vector2(0, gridSize);
            handle.DrawLine(verticalStart, verticalEnd, DevicePalettes.PhosphorDim.WithAlpha(0.35f));

            var horizontalStart = gridTopLeft + new Vector2(0, i * cellStep);
            var horizontalEnd = horizontalStart + new Vector2(gridSize, 0);
            handle.DrawLine(horizontalStart, horizontalEnd, DevicePalettes.PhosphorDim.WithAlpha(0.35f));
        }

        handle.DrawRect(new UIBox2(gridTopLeft, gridBottomRight), DevicePalettes.PhosphorDim, false);

        var gridScale = gridSize / GridLines;

        Vector2? target = null; // BW
        foreach (var entry in _gpsEntries)
        {
            if (entry.Coordinates.MapId != _gpsCoordinates.MapId)
                continue;

            var worldVec = entry.Coordinates.Position - _gpsCoordinates.Position;

            var screenVec = _eyeManager.CurrentEye.Rotation.RotateVec(worldVec);

            screenVec.Y = -screenVec.Y;

            var gridPos = center + screenVec * gridScale;

            var clampedPos = gridPos;
            clampedPos.X = Math.Clamp(clampedPos.X, gridTopLeft.X, gridBottomRight.X);
            clampedPos.Y = Math.Clamp(clampedPos.Y, gridTopLeft.Y, gridBottomRight.Y);

            var isSelected = _trackedEntity == entry.NetEntity;
            // BW start: told apart by shape: a dot, a larger one for distress, corners around the chosen one
            var radius = (entry.IsDistress ? DistressDotRadius : DotRadius) * UIScale;
            handle.DrawRect(Square(clampedPos, radius), entry.IsDistress ? DevicePalettes.Rust : DevicePalettes.Phosphor);
            if (isSelected)
                target = clampedPos;
        }

        // Over all the dots, a crowd of beacons must not hide them.
        if (target is { } at)
            DrawTarget(handle, at);
        DrawSelf(handle, center);
    }

    private void DrawTarget(DrawingHandleScreen handle, Vector2 at)
    {
        var size = SelectedDotRadius * UIScale + 2;
        var arm = MathF.Round(5 * UIScale);
        var line = MathF.Round(2 * UIScale);
        foreach (var (x, y) in new[] { (-1, -1), (1, -1), (-1, 1), (1, 1) })
        {
            var corner = at + new Vector2(x, y) * size;
            Bar(handle, corner, new Vector2(-x * arm, y * line), DevicePalettes.Accent);
            Bar(handle, corner, new Vector2(x * line, -y * arm), DevicePalettes.Accent);
        }
    }

    /// <summary>This receiver: a cross with nothing in its middle, on a dark ground that keeps the dots away.</summary>
    private void DrawSelf(DrawingHandleScreen handle, Vector2 center)
    {
        var gap = MathF.Round(3 * UIScale);
        var arm = MathF.Round(9 * UIScale);
        var half = MathF.Max(1, MathF.Round(UIScale));
        foreach (var grow in new[] { half, 0 })
        {
            var color = grow > 0 ? DevicePalettes.Well : DevicePalettes.Text;
            foreach (var way in new[] { -1, 1 })
            {
                Bar(handle, center + new Vector2(way * (gap - grow), -half - grow), new Vector2(way * (arm - gap + 2 * grow), 2 * (half + grow)), color);
                Bar(handle, center + new Vector2(-half - grow, way * (gap - grow)), new Vector2(2 * (half + grow), way * (arm - gap + 2 * grow)), color);
            }
        }
    }

    private static void Bar(DrawingHandleScreen handle, Vector2 from, Vector2 size, Color color)
    {
        var to = from + size;
        handle.DrawRect(new UIBox2(Vector2.Min(from, to), Vector2.Max(from, to)), color);
    }

    private static UIBox2 Square(Vector2 center, float radius)
        => new(center - new Vector2(radius, radius), center + new Vector2(radius, radius));
    // BW end

    protected override void MouseWheel(GUIMouseWheelEventArgs args)
    {
        base.MouseWheel(args);
        _zoom = Math.Clamp(_zoom - args.Delta.Y * 1f / ScrollSensitivity * _zoom, MinZoom, MaxZoom);
    }
}
