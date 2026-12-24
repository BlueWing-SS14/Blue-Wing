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
///     right one round two rollers and past the head, and the reels turn while the machine works.
/// </summary>
public sealed partial class TapeBay : Control
{
    private const float Hub = 7;
    private const float Full = 19;
    private const float Roller = 5;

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
            pen.Part(60, 74, 18, 8, DevicePalettes.Copper, DevicePalettes.CopperLight);
            pen.Part(66, 72, 6, 4, DevicePalettes.Steel, DevicePalettes.Paper);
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

        // The open side of the cassette: the tape comes down, goes round the rollers and past the head.
        pen.Rect(18, 66, 102, 13, DevicePalettes.Outline);
        pen.Rect(19, 66, 100, 13, DevicePalettes.Bakelite);
        pen.Part(60, 76, 18, 6, DevicePalettes.Copper, DevicePalettes.CopperLight);
        pen.Part(66, 74, 6, 4, DevicePalettes.Steel, DevicePalettes.Paper);

        var left = new Vector2(24, 70);
        var end = new Vector2(114, 70);
        pen.Line(Tangent(new Vector2(44, 45), Radius(1 - right), left, Roller, -1, out var down), down, 1, DevicePalettes.Copper);
        pen.Line(Tangent(new Vector2(94, 45), Radius(right), end, Roller, 1, out var up), up, 1, DevicePalettes.Copper);
        pen.Rect(left.X, left.Y + Roller - 1, end.X - left.X, 1, DevicePalettes.Copper);
        Guide(pen, left);
        Guide(pen, end);
    }

    /// <summary>
    ///     The straight part of the tape between a reel and a roller, on the outer side of both. It moves as the reel
    ///     gets thinner.
    /// </summary>
    private static Vector2 Tangent(Vector2 reel, float radius, Vector2 roller, float rollerRadius, int side, out Vector2 end)
    {
        var way = roller - reel;
        var distance = way.Length();
        way /= distance;
        var along = (radius - rollerRadius) / distance;
        var across = MathF.Sqrt(Math.Max(0, 1 - along * along));
        var normal = way * along + new Vector2(-way.Y, way.X) * across;
        if (MathF.Sign(normal.X) != side)
            normal = way * along - new Vector2(-way.Y, way.X) * across;

        end = roller + normal * rollerRadius;
        return reel + normal * radius;
    }

    private static void Guide(DevicePen pen, Vector2 at)
    {
        pen.Disc(at.X, at.Y, Roller - 1, DevicePalettes.Steel);
        pen.Disc(at.X, at.Y, Roller - 2, DevicePalettes.SteelDark);
        pen.Rect(at.X, at.Y, 1, 1, DevicePalettes.Paper);
    }

    /// <summary>The same length of tape takes less room on the outside of a reel.</summary>
    private static float Radius(float share)
    {
        return Math.Min(18, MathF.Round(MathF.Sqrt(MathHelper.Lerp(Hub * Hub, Full * Full, share))));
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
        var radius = Radius(share);
        if (radius > Hub)
        {
            pen.Disc(x, y, radius, DevicePalettes.CopperDark);
            pen.Disc(x, y, radius - 2, DevicePalettes.Outline);
            pen.Disc(x, y, radius - 3, DevicePalettes.CopperDark);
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
