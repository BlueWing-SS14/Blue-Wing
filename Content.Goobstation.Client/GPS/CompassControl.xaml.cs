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
    private const float DotRadius = 3f;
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

        // BW start: this receiver is a cross
        var arm = 6f * UIScale;
        handle.DrawRect(new UIBox2(center - new Vector2(arm, UIScale), center + new Vector2(arm, UIScale)), DevicePalettes.Text);
        handle.DrawRect(new UIBox2(center - new Vector2(UIScale, arm), center + new Vector2(UIScale, arm)), DevicePalettes.Text);
        // BW end

        var gridScale = gridSize / GridLines;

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
            // BW start: told apart by shape too, the chosen one is in a frame and distress is larger
            var radius = (entry.IsDistress ? DistressDotRadius : DotRadius) * UIScale;
            var color = entry.IsDistress ? DevicePalettes.Rust : DevicePalettes.Phosphor;
            handle.DrawRect(Square(clampedPos, radius), color);
            if (!isSelected)
                continue;

            for (var i = 0f; i < 2f * UIScale; i++)
            {
                handle.DrawRect(Square(clampedPos, SelectedDotRadius * UIScale + 2f + i), DevicePalettes.Accent, false);
            }
        }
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
