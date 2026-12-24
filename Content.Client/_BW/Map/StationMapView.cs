// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client.Pinpointer.UI;
using Content.Client.Stylesheets;
using Content.Shared.CCVar;
using Content.Shared.Pinpointer;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Shared.Configuration;
using Robust.Shared.Input;
using Robust.Shared.Map;
using Robust.Shared.Map.Components;
using Robust.Shared.Timing;
using static Content.Shared.Pinpointer.SharedNavMapSystem;

namespace Content.Client._BW.Map;

/// <summary>
///     The station on the screen of a map terminal: walls under a grid of lettered sectors, names that never lie on top of
///     each other, a mark for where you are and a frame around the chosen place. A click on a place chooses it.
/// </summary>
public sealed partial class StationMapView : NavMapControl
{
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IResourceCache _resources = default!;

    /// <summary>Side of a sector, in tiles.</summary>
    public const int SectorSize = 16;

    /// <summary>How close to a place a click has to be, in virtual pixels.</summary>
    private const float ClickRange = 26;

    private readonly Font _font;
    private readonly List<UIBox2> _taken = new();
    private readonly SharedTransformSystem _transform;

    private Vector2? _glideTo;

    private NetEntity? _selected;

    /// <summary>The chosen place as it is now. Null once it is gone from the map.</summary>
    public NavMapBeacon? Selected =>
        _selected is { } id && EntManager.TryGetComponent(MapUid, out NavMapComponent? navMap) && navMap.Beacons.TryGetValue(id, out var beacon)
            ? beacon
            : null;

    /// <summary>Whose place is marked on the map.</summary>
    public EntityUid? Tracked { get; set; }

    public event Action<NavMapBeacon>? BeaconSelected;

    public StationMapView()
    {
        IoCManager.InjectDependencies(this);

        _transform = EntManager.System<SharedTransformSystem>();
        _font = TerminalStylesheet.CreateFont(_resources, 12);
        ShowToolbar = false;
    }

    /// <summary>Center of mass of the station, the map is drawn around it.</summary>
    private Vector2 Middle => GetOffset() - Offset;

    public void Select(NavMapBeacon beacon, bool center = true)
    {
        _selected = beacon.NetEnt;
        if (center)
            GlideTo(beacon.Position);

        BeaconSelected?.Invoke(beacon);
    }

    /// <summary>Moves the map until a point of the station is in the middle.</summary>
    public void GlideTo(Vector2 position)
    {
        Recentering = false;
        _glideTo = position - Middle;
    }

    public void GlideToMiddle()
    {
        Recentering = false;
        _glideTo = Vector2.Zero;
    }

    /// <summary>One press of a zoom key.</summary>
    public void Zoom(bool closer)
    {
        AddRadarRange(ActualRadarRange * (closer ? -0.25f : 0.33f));
    }

    public float ZoomLevel => DefaultDisplayedRange / WorldRange;

    /// <summary>Whether the marked one is on the station itself, not on a shuttle beside it or in space.</summary>
    public bool TrackedAboard =>
        Tracked is { } tracked && MapUid is { } map && EntManager.TryGetComponent(tracked, out TransformComponent? xform) && xform.GridUid == map;

    /// <summary>Where the marked one is, in the coordinates of the station. Null when it is not even near.</summary>
    public Vector2? GetTrackedPosition()
    {
        if (Tracked is not { } tracked || MapUid is not { } map || !EntManager.TryGetComponent(tracked, out TransformComponent? xform))
            return null;

        // Things in hands and bags stand where their owner does.
        var coordinates = _transform.GetMapCoordinates(tracked, xform);
        if (!EntManager.TryGetComponent(map, out TransformComponent? station) || station.MapID != coordinates.MapId)
            return null;

        return Vector2.Transform(coordinates.Position, _transform.GetInvWorldMatrix(station));
    }

    /// <summary>Name of a sector: a letter from the west and a number from the north.</summary>
    public string GetSector(Vector2 position)
    {
        if (!EntManager.TryGetComponent(MapUid, out MapGridComponent? grid))
            return "--";

        var column = (int) MathF.Floor((position.X - grid.LocalAABB.Left) / SectorSize);
        var row = (int) MathF.Floor((grid.LocalAABB.Top - position.Y) / SectorSize);
        return GetLetter(column) + (row + 1).ToString();
    }

    private static string GetLetter(int column)
    {
        const string letters = "ABCDEFGHIJKLMNOPQRSTUVWXYZ";
        return column < 0 || column >= letters.Length ? "?" : letters.Substring(column, 1);
    }

    protected override void KeyBindDown(GUIBoundKeyEventArgs args)
    {
        base.KeyBindDown(args);

        if (args.Function == EngineKeyFunctions.Use)
            _glideTo = null;
    }

    protected override void KeyBindUp(GUIBoundKeyEventArgs args)
    {
        base.KeyBindUp(args);

        if (args.Function != EngineKeyFunctions.UIClick || !EntManager.TryGetComponent(MapUid, out NavMapComponent? navMap))
            return;

        if ((StartDragPosition - args.PointerLocation.Position).Length() > MinDragDistance)
            return;

        var clicked = args.PointerLocation.Position - GlobalPixelPosition;
        var best = ClickRange * UIScale;
        NavMapBeacon? found = null;
        foreach (var beacon in navMap.Beacons.Values)
        {
            var distance = (ToScreen(beacon.Position) - clicked).Length();
            if (distance >= best)
                continue;

            best = distance;
            found = beacon;
        }

        if (found is { } place)
            Select(place, center: false);
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        if (_glideTo is not { } target)
            return;

        if (_config.GetCVar(CCVars.ReducedMotion) || (target - Offset).Length() < 0.05f)
        {
            Offset = target;
            _glideTo = null;
            return;
        }

        Offset = Vector2.Lerp(Offset, target, Math.Min(1, args.DeltaSeconds * 9));
    }

    private Vector2 ToScreen(Vector2 position)
    {
        position -= GetOffset();
        return ScalePosition(position with { Y = -position.Y });
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        handle.DrawRect(PixelSizeBox, TerminalPalette.Glass);
        DrawSectors(handle);

        base.Draw(handle);

        // Over the walls and the names.
        if (GetTrackedPosition() is { } position)
            DrawTracked(handle, ToScreen(position));

        if (Selected is { } selected)
            DrawFrame(handle, ToScreen(selected.Position));

        DrawRuler(handle);
        DrawScale(handle);
    }

    private float Line => Math.Max(1, MathF.Round(UIScale));

    private void DrawSectors(DrawingHandleScreen handle)
    {
        if (!EntManager.TryGetComponent(MapUid, out MapGridComponent? grid))
            return;

        var bounds = grid.LocalAABB;
        for (var x = bounds.Left; x < bounds.Right + SectorSize; x += SectorSize)
        {
            var at = MathF.Round(ToScreen(new Vector2(x, 0)).X);
            handle.DrawRect(new UIBox2(at, 0, at + Line, PixelHeight), TerminalPalette.GlassHover);
        }

        for (var y = bounds.Top; y > bounds.Bottom - SectorSize; y -= SectorSize)
        {
            var at = MathF.Round(ToScreen(new Vector2(0, y)).Y);
            handle.DrawRect(new UIBox2(0, at, PixelWidth, at + Line), TerminalPalette.GlassHover);
        }
    }

    /// <summary>Letters along the top and numbers down the side, on strips of clean glass.</summary>
    private void DrawRuler(DrawingHandleScreen handle)
    {
        if (!EntManager.TryGetComponent(MapUid, out MapGridComponent? grid))
            return;

        var strip = MathF.Round(20 * UIScale);
        handle.DrawRect(new UIBox2(0, 0, PixelWidth, strip), TerminalPalette.GlassField);
        handle.DrawRect(new UIBox2(0, 0, strip, PixelHeight), TerminalPalette.GlassField);
        handle.DrawRect(new UIBox2(strip, strip, PixelWidth, strip + Line), TerminalPalette.Line);
        handle.DrawRect(new UIBox2(strip, strip, strip + Line, PixelHeight), TerminalPalette.Line);

        var here = TrackedAboard && GetTrackedPosition() is { } position ? GetSector(position) : null;
        var bounds = grid.LocalAABB;
        var columns = (int) MathF.Ceiling(bounds.Width / SectorSize);
        for (var i = 0; i < columns; i++)
        {
            var letter = GetLetter(i);
            var x = ToScreen(new Vector2(bounds.Left + (i + 0.5f) * SectorSize, 0)).X;
            if (x > strip * 1.6f && x < PixelWidth - strip / 2)
                DrawCentered(handle, letter, new Vector2(x, strip / 2), here != null && here.StartsWith(letter));
        }

        var rows = (int) MathF.Ceiling(bounds.Height / SectorSize);
        for (var i = 0; i < rows; i++)
        {
            var number = (i + 1).ToString();
            var y = ToScreen(new Vector2(0, bounds.Top - (i + 0.5f) * SectorSize)).Y;
            if (y > strip * 1.6f && y < PixelHeight - strip / 2)
                DrawCentered(handle, number, new Vector2(strip / 2, y), here != null && here.Substring(1) == number);
        }
    }

    private void DrawCentered(DrawingHandleScreen handle, string text, Vector2 at, bool lit)
    {
        var size = handle.GetDimensions(_font, text, UIScale);
        at -= size / 2;
        handle.DrawString(_font, new Vector2(MathF.Round(at.X), MathF.Round(at.Y)), text, UIScale, lit ? TerminalPalette.Amber : TerminalPalette.Dim);
    }

    protected override void DrawBeacons(DrawingHandleScreen handle, NavMapComponent navMap, Vector2 offset)
    {
        _taken.Clear();

        // The chosen name has the right of way.
        if (Selected is { } selected)
            DrawBeacon(handle, selected, true);

        foreach (var beacon in navMap.Beacons.Values)
        {
            if (beacon.NetEnt != Selected?.NetEnt)
                DrawBeacon(handle, beacon, false);
        }
    }

    /// <summary>
    ///     A square in the colour of the department with the name under it. Without room for the name only the square is left.
    /// </summary>
    private void DrawBeacon(DrawingHandleScreen handle, NavMapBeacon beacon, bool chosen)
    {
        var at = ToScreen(beacon.Position);
        if (!PixelSizeBox.Contains((int) at.X, (int) at.Y) || at.X < 20 * UIScale || at.Y < 20 * UIScale)
            return;

        var scale = UIScale;
        var half = MathF.Round(3 * scale);
        at = new Vector2(MathF.Round(at.X), MathF.Round(at.Y));
        handle.DrawRect(new UIBox2(at.X - half - Line, at.Y - half - Line, at.X + half + Line, at.Y + half + Line), TerminalPalette.Glass);
        handle.DrawRect(new UIBox2(at.X - half, at.Y - half, at.X + half, at.Y + half), TerminalPalette.Readable(beacon.Color));

        var size = handle.GetDimensions(_font, beacon.Text, scale);
        // Near an edge the name moves inside, a half of it says nothing.
        var left = Math.Clamp(at.X - size.X / 2, 24 * scale, Math.Max(24 * scale, PixelWidth - size.X - 4 * scale));
        var corner = new Vector2(MathF.Round(left), at.Y + half + 3 * scale);
        var box = UIBox2.FromDimensions(corner - new Vector2(3, 0) * scale, size + new Vector2(6, 0) * scale);
        if (!chosen)
        {
            foreach (var other in _taken)
            {
                if (box.Left < other.Right && box.Right > other.Left && box.Top < other.Bottom && box.Bottom > other.Top)
                    return;
            }
        }

        _taken.Add(box);
        handle.DrawRect(box, TerminalPalette.Glass.WithAlpha(0.8f));
        handle.DrawString(_font, corner, beacon.Text, scale, chosen ? TerminalPalette.Bright : TerminalPalette.Text);
    }

    /// <summary>Corners of a square around the chosen place.</summary>
    private void DrawFrame(DrawingHandleScreen handle, Vector2 at)
    {
        var size = MathF.Round(14 * UIScale);
        var arm = MathF.Round(7 * UIScale);
        var thick = MathF.Max(2, MathF.Round(2 * UIScale));
        foreach (var x in new[] { -1, 1 })
        {
            foreach (var y in new[] { -1, 1 })
            {
                var corner = new Vector2(MathF.Round(at.X) + x * size, MathF.Round(at.Y) + y * size);
                handle.DrawRect(Ordered(corner, corner + new Vector2(-x * arm, y * thick)), TerminalPalette.Bright);
                handle.DrawRect(Ordered(corner, corner + new Vector2(x * thick, -y * arm)), TerminalPalette.Bright);
            }
        }
    }

    private static UIBox2 Ordered(Vector2 a, Vector2 b)
    {
        return new UIBox2(Vector2.Min(a, b), Vector2.Max(a, b));
    }

    /// <summary>Thin lines across the whole map meet where you stand, so the mark is found at any zoom.</summary>
    private void DrawTracked(DrawingHandleScreen handle, Vector2 at)
    {
        at = new Vector2(MathF.Round(at.X), MathF.Round(at.Y));
        var gap = 12 * UIScale;
        var faint = TerminalPalette.Amber.WithAlpha(0.35f);
        // The map can be dragged until the mark is at the edge or past it, a line has no length there.
        handle.DrawRect(new UIBox2(0, at.Y, Math.Max(0, at.X - gap), at.Y + Line), faint);
        handle.DrawRect(new UIBox2(Math.Min(PixelWidth, at.X + gap), at.Y, PixelWidth, at.Y + Line), faint);
        handle.DrawRect(new UIBox2(at.X, 0, at.X + Line, Math.Max(0, at.Y - gap)), faint);
        handle.DrawRect(new UIBox2(at.X, Math.Min(PixelHeight, at.Y + gap), at.X + Line, PixelHeight), faint);

        // A diamond made of rows, like everything else on this screen.
        var cell = MathF.Max(1, MathF.Round(2 * UIScale));
        for (var row = -4; row <= 4; row++)
        {
            var half = (4 - Math.Abs(row)) * cell;
            handle.DrawRect(new UIBox2(at.X - half - cell, at.Y + row * cell, at.X + half + cell, at.Y + (row + 1) * cell), TerminalPalette.Glass);
        }

        for (var row = -3; row <= 3; row++)
        {
            var half = (3 - Math.Abs(row)) * cell;
            handle.DrawRect(new UIBox2(at.X - half, at.Y + row * cell, at.X + half + cell, at.Y + (row + 1) * cell), TerminalPalette.Amber);
        }
    }

    /// <summary>A measure of the length that fits the zoom.</summary>
    private void DrawScale(DrawingHandleScreen handle)
    {
        var meters = WorldRange switch
        {
            < 16 => 5,
            < 40 => 10,
            < 80 => 20,
            _ => 50,
        };

        var length = MathF.Round(meters * MinimapScale);
        var right = PixelWidth - 12 * UIScale;
        var bottom = PixelHeight - 12 * UIScale;
        var tick = 6 * UIScale;
        var text = Loc.GetString("bw-terminal-map-meters", ("meters", meters));
        var size = handle.GetDimensions(_font, text, UIScale);

        handle.DrawRect(new UIBox2(right - length - 8 * UIScale, bottom - tick - size.Y - 4 * UIScale, PixelWidth, PixelHeight), TerminalPalette.Glass.WithAlpha(0.8f));
        handle.DrawRect(new UIBox2(right - length, bottom - Line, right, bottom), TerminalPalette.Text);
        handle.DrawRect(new UIBox2(right - length, bottom - tick, right - length + Line, bottom), TerminalPalette.Text);
        handle.DrawRect(new UIBox2(right - Line, bottom - tick, right, bottom), TerminalPalette.Text);
        handle.DrawString(_font, new Vector2(MathF.Round(right - (length + size.X) / 2), MathF.Round(bottom - tick - size.Y)), text, UIScale, TerminalPalette.Text);
    }
}
