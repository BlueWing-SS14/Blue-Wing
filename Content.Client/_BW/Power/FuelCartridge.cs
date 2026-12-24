// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Content.Shared.CCVar;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Shared.Configuration;
using Robust.Shared.Timing;

namespace Content.Client._BW.Power;

/// <summary>
///     The window of a cartridge with sheets of fuel: a spring presses a plate on the stack, and the stack gets lower as
///     the sheets go. The one for dangerous fuel is armoured and shows less.
/// </summary>
public sealed partial class FuelCartridge : Control
{
    [Dependency] private IConfigurationManager _config = default!;

    private const float SheetHeight = 3;
    private const float PlateHeight = 5;
    private const float FeedHeight = 6;
    private const int Coils = 5;

    /// <summary>The part of the height that a full stack takes, the rest is for the pressed spring.</summary>
    private const float FullStack = 0.66f;

    private float _shown;
    private bool _drawn;

    /// <summary>How full the cartridge is, from 0 to 1.</summary>
    public float Level;

    /// <summary>Whether the fuel is dangerous.</summary>
    public bool Armoured;

    public Color Sheet = DevicePalettes.Steel;
    public Color SheetLight = DevicePalettes.Paper;

    public FuelCartridge()
    {
        IoCManager.InjectDependencies(this);
        MinSize = new Vector2(120, 130);
        SetWidth = 120;
        HorizontalAlignment = HAlignment.Center;
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        var target = float.IsFinite(Level) ? Math.Clamp(Level, 0, 1) : 0;
        _shown = !_drawn || _config.GetCVar(CCVars.ReducedMotion)
            ? target
            : MathHelper.Lerp(_shown, target, Math.Min(1, args.DeltaSeconds * 5));
        _drawn = true;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var width = MathF.Floor(Width / DevicePen.Cell);
        var height = MathF.Floor(Height / DevicePen.Cell);
        var side = Armoured ? 13f : 5f;
        var left = side;
        var inner = width - side * 2;
        const float top = 4;
        var bottom = height - FeedHeight - 2;
        var room = bottom - top;

        pen.Part(0, 0, width, height, Armoured ? DevicePalettes.Key.PressedElement : DevicePalettes.Key.Element, DevicePalettes.Steel);
        pen.Rect(left - 1, top - 1, inner + 2, room + 2, DevicePalettes.Outline);
        pen.Rect(left, top, inner, room, DevicePalettes.Well);

        // The guides the plate goes along.
        foreach (var x in new[] { left + 1, left + inner - 3 })
        {
            pen.Rect(x, top, 2, room, DevicePalettes.SteelDark);
            pen.Rect(x, top, 1, room, DevicePalettes.TextFaint);
        }

        // The stack. There are never hundreds of sheets in it, only as many as are told apart.
        var most = (int) MathF.Floor(room * FullStack / SheetHeight);
        var sheets = _shown <= 0.0001f ? 0 : Math.Max(1, (int) MathF.Ceiling(_shown * most - 0.01f));
        for (var i = 0; i < sheets; i++)
        {
            // They do not lie quite even.
            var shift = i % 5 == 2 ? 1 : i % 7 == 4 ? -1 : 0;
            var y = bottom - (i + 1) * SheetHeight;
            pen.Rect(left + 4 + shift, y, inner - 8, SheetHeight, DevicePalettes.Outline);
            pen.Rect(left + 4 + shift, y, inner - 8, 2, Sheet);
            if (Armoured)
            {
                // Cast slugs with a groove in the middle.
                pen.Rect(left + 4 + shift, y, inner - 8, 1, SheetLight.WithAlpha(0.5f));
                pen.Rect(left + MathF.Floor(inner / 2) - 2 + shift, y, 4, 2, DevicePalettes.PhosphorDim);
            }
            else
            {
                // Crystal, it glints here and there.
                pen.Rect(left + 4 + shift, y, inner - 8, 1, SheetLight.WithAlpha(0.35f));
                pen.Rect(left + 7 + i * 11 % (inner - 16), y, 3, 1, SheetLight);
                pen.Rect(left + 7 + (i * 17 + 9) % (inner - 16), y + 1, 2, 1, SheetLight.WithAlpha(0.7f));
            }
        }

        // The plate and the spring over it.
        var plate = bottom - sheets * SheetHeight - PlateHeight;
        var middle = MathF.Floor(width / 2);
        var last = new Vector2(middle, top);
        var swing = MathF.Min(9, inner / 2 - 6);
        for (var i = 1; i <= Coils * 2; i++)
        {
            var next = new Vector2(middle + (i == Coils * 2 ? 0 : i % 2 == 0 ? -swing : swing), MathHelper.Lerp(top, plate, i / (Coils * 2f)));
            pen.Line(last, next, 1, i % 2 == 0 ? DevicePalettes.Steel : DevicePalettes.TextFaint);
            last = next;
        }

        pen.Part(left, plate, inner, PlateHeight, DevicePalettes.SteelDark, DevicePalettes.Steel);
        pen.Rect(middle - 3, plate + 2, 6, 2, DevicePalettes.Outline);

        // Light along the glass.
        pen.Rect(left + 1, top, 1, room, DevicePalettes.Paper.WithAlpha(0.14f));

        if (Armoured)
            DrawArmour(pen, width, height, left, inner, room, top);

        // The mouth at the bottom, where the sheets go one by one.
        pen.Part(left - 3, bottom, inner + 6, FeedHeight, DevicePalettes.SteelDark, DevicePalettes.Steel);
        var mouth = Armoured ? 8 : inner - 10;
        pen.Rect(middle - MathF.Floor(mouth / 2), bottom + 2, mouth, 2, DevicePalettes.Outline);
    }

    private static void DrawArmour(DevicePen pen, float width, float height, float left, float inner, float room, float top)
    {
        // Bolts of the thick frame.
        foreach (var x in new[] { 4f, width - 7 })
        {
            foreach (var y in new[] { 5f, MathF.Floor(height / 2) - 1, height - 9 })
            {
                pen.Part(x - 1, y - 1, 5, 5, DevicePalettes.SteelDark, DevicePalettes.Steel);
            }
        }

        // Two clamps over the glass.
        for (var i = 1; i <= 2; i++)
        {
            var y = top + MathF.Round(room * i / 3) - 3;
            pen.Part(left - 4, y, inner + 8, 6, DevicePalettes.SteelDark, DevicePalettes.Steel);
            pen.Rect(left - 2, y + 2, 2, 2, DevicePalettes.Outline);
            pen.Rect(left + inner, y + 2, 2, 2, DevicePalettes.Outline);
        }
    }
}

/// <summary>
///     Engraved arrows that tell where a cartridge comes out.
/// </summary>
public sealed class PullArrows : Control
{
    public PullArrows()
    {
        SetSize = new Vector2(100, 12);
        HorizontalAlignment = HAlignment.Center;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        for (var i = 0; i < 3; i++)
        {
            var middle = 7 + i * 18;
            for (var row = 0; row < 5; row++)
            {
                pen.Rect(middle - 4 + row, row + 1, 9 - row * 2, 1, DevicePalettes.Outline);
                pen.Rect(middle - 4 + row, row, 9 - row * 2, 1, DevicePalettes.TextDim);
            }
        }
    }
}
