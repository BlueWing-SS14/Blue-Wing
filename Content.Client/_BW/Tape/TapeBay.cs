// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Content.Shared.CCVar;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Shared.Configuration;
using Robust.Shared.Timing;

namespace Content.Client._BW.Tape;

/// <summary>
///     The bay of a tape recorder behind a glass lid, with the cassette in it. The tape goes from the left reel to the
///     right one, and the reels turn while the machine works.
/// </summary>
public sealed partial class TapeBay : Control
{
    private const float Hub = 7;
    private const float Full = 19;

    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IResourceCache _cache = default!;

    private readonly Font _font;
    private float _angle;

    public bool Loaded;

    /// <summary>What is written on the cassette.</summary>
    public string Title = string.Empty;

    /// <summary>How much of the tape is on the right reel, from 0 to 1.</summary>
    public float Progress;

    /// <summary>Turns in a second, below zero when the tape goes back.</summary>
    public float Speed;

    public TapeBay()
    {
        IoCManager.InjectDependencies(this);
        _font = new VectorFont(_cache.GetResource<FontResource>("/Fonts/NotoSans/NotoSans-Regular.ttf"), 10);
        SetSize = new Vector2(276, 164);
        HorizontalAlignment = HAlignment.Center;
        RectClipContent = true;
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        if (Loaded && !_config.GetCVar(CCVars.ReducedMotion))
            _angle = (_angle + args.DeltaSeconds * Speed * MathF.Tau) % MathF.Tau;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        pen.Rect(0, 0, 138, 82, DevicePalettes.Outline);
        pen.Rect(1, 1, 136, 80, DevicePalettes.Well);
        pen.Rect(0, 81, 138, 1, DevicePalettes.SteelDark);

        if (!Loaded)
        {
            // Spindles and the head wait for a cassette.
            Spindle(pen, 44, 44);
            Spindle(pen, 94, 44);
            pen.Part(60, 72, 18, 8, DevicePalettes.Copper, DevicePalettes.CopperLight);
            pen.Part(36, 74, 8, 6, DevicePalettes.SteelDark, DevicePalettes.Steel);
            pen.Part(94, 74, 8, 6, DevicePalettes.SteelDark, DevicePalettes.Steel);
            return;
        }

        pen.Part(8, 5, 122, 74, DevicePalettes.SteelDark, DevicePalettes.Steel);
        foreach (var (x, y) in new[] { (11, 8), (125, 8), (11, 74), (125, 74) })
        {
            pen.Rect(x, y, 2, 2, DevicePalettes.Outline);
        }

        // The label with a ruled line and what somebody has written on it.
        pen.Rect(16, 9, 106, 13, DevicePalettes.Paper);
        pen.Rect(16, 9, 106, 2, DevicePalettes.HandleRed);
        pen.Rect(19, 20, 100, 1, DevicePalettes.Steel);
        pen.Text(_font, Shorten(handle, Title), 69, 15.5f, DevicePalettes.Ink);

        // The window. The tape cannot be thicker than the space between the reels.
        pen.Rect(18, 25, 102, 40, DevicePalettes.Outline);
        pen.Rect(19, 26, 100, 38, DevicePalettes.Bakelite);
        var right = Math.Clamp(Progress, 0, 1);
        Reel(pen, 44, 45, 1 - right);
        Reel(pen, 94, 45, right);

        pen.Rect(44, 68, 50, 11, DevicePalettes.Outline);
        pen.Rect(45, 69, 48, 10, DevicePalettes.Key.PressedElement);
        pen.Rect(52, 72, 3, 3, DevicePalettes.Outline);
        pen.Rect(83, 72, 3, 3, DevicePalettes.Outline);
    }

    private string Shorten(DrawingHandleScreen handle, string text)
    {
        var room = 100 * DevicePen.Cell * UIScale;
        if (handle.GetDimensions(_font, text, UIScale).X <= room)
            return text;

        while (text.Length > 1 && handle.GetDimensions(_font, text + "...", UIScale).X > room)
        {
            text = text[..^1];
        }

        return text + "...";
    }

    private void Reel(DevicePen pen, float x, float y, float share)
    {
        // The same length of tape takes less room on the outside of a reel.
        var radius = MathF.Round(MathF.Sqrt(MathHelper.Lerp(Hub * Hub, Full * Full, share)));
        if (radius > Hub)
        {
            pen.Disc(x, y, Math.Min(radius, 18), DevicePalettes.CopperDark);
            pen.Disc(x, y, Math.Min(radius, 18) - 2, DevicePalettes.Outline);
            pen.Disc(x, y, Math.Min(radius, 18) - 3, DevicePalettes.CopperDark);
        }

        pen.Disc(x, y, Hub, DevicePalettes.Steel);
        pen.Disc(x, y, Hub - 2, DevicePalettes.Outline);
        for (var i = 0; i < 6; i++)
        {
            var angle = _angle + i * MathF.Tau / 6;
            var way = new Vector2(MathF.Sin(angle), -MathF.Cos(angle));
            var from = new Vector2(x, y) + way * 4;
            pen.Line(from, from + way * 1.5f, 2, DevicePalettes.Paper);
        }
    }

    private static void Spindle(DevicePen pen, float x, float y)
    {
        pen.Disc(x, y, 8, DevicePalettes.Bakelite);
        pen.RoundPart(x, y, 4, DevicePalettes.SteelDark, DevicePalettes.Steel);
    }
}
