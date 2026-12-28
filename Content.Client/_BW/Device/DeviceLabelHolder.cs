// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Device;

/// <summary>
///     A metal frame for a paper label that can be changed, held by two bent lugs. Without a label the frame is empty.
/// </summary>
public sealed class DeviceLabelHolder : Control
{
    private const int MaxLines = 2;
    private const float LineHeight = 7;

    private readonly StyleBoxTexture _paper;
    private readonly Font _font;
    private readonly List<string> _lines = [];
    private string? _text;
    private float _wrappedFor;

    /// <summary>What is written on the paper. Wraps to two lines, what does not fit is in the tooltip.</summary>
    public string? Text
    {
        get => _text;
        set
        {
            if (_text == value)
                return;

            _text = value;
            _wrappedFor = 0;
            ToolTip = value;
        }
    }

    public DeviceLabelHolder()
    {
        var cache = IoCManager.Resolve<IResourceCache>();
        _paper = new StyleBoxTexture { Texture = cache.GetTexture(DeviceStylesheet.DeviceRoot / "tag.png"), Modulate = DevicePalettes.Paper };
        _paper.SetPatchMargin(StyleBox.Margin.All, 4);
        _font = cache.GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
        SetSize = new Vector2(156, 46);
        HorizontalAlignment = HAlignment.Center;
        MouseFilter = MouseFilterMode.Pass;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var width = MathF.Floor(Width / DevicePen.Cell);
        var height = MathF.Floor(Height / DevicePen.Cell);
        pen.Part(0, 0, width, height, DevicePalettes.SteelDark, DevicePalettes.Steel);
        pen.Rect(3, 3, width - 6, height - 6, DevicePalettes.Outline);

        if (string.IsNullOrEmpty(_text))
        {
            // The bare back of the frame, scratched by the labels it has held.
            pen.Rect(4, 4, width - 8, height - 8, DevicePalettes.Well);
            pen.Rect(12, 8, 9, 1, DevicePalettes.SteelDark);
            pen.Rect(width - 26, height - 9, 12, 1, DevicePalettes.SteelDark);
        }
        else
        {
            var cell = DevicePen.Cell * UIScale;
            _paper.Draw(handle, new UIBox2(MathF.Round(4 * cell), MathF.Round(4 * cell), MathF.Round((width - 4) * cell), MathF.Round((height - 4) * cell)), UIScale);
            // Grease from fingers in the corners.
            pen.Rect(width - 13, height - 6, 6, 1, DevicePalettes.InkDim.WithAlpha(0.25f));
            pen.Rect(width - 11, height - 7, 3, 1, DevicePalettes.InkDim.WithAlpha(0.18f));
            pen.Rect(8, 5, 5, 1, DevicePalettes.InkDim.WithAlpha(0.18f));

            Wrap(handle, (width - 18) * cell);
            for (var i = 0; i < _lines.Count; i++)
            {
                pen.Text(_font, _lines[i], width / 2, height / 2 + (i - (_lines.Count - 1) / 2f) * LineHeight, DevicePalettes.Ink);
            }
        }

        Lug(pen, 1, height, false);
        Lug(pen, width - 7, height, true);
    }

    private static void Lug(DevicePen pen, float x, float height, bool right)
    {
        var y = MathF.Floor(height / 2) - 4;
        pen.Part(x, y, 6, 9, DevicePalettes.SteelDark, DevicePalettes.Steel);
        // The bend.
        pen.Rect(right ? x + 1 : x + 4, y + 1, 1, 7, DevicePalettes.Steel);
    }

    private void Wrap(DrawingHandleScreen handle, float room)
    {
        if (MathHelper.CloseTo(_wrappedFor, room))
            return;

        _wrappedFor = room;
        _lines.Clear();
        var line = string.Empty;
        foreach (var word in _text!.Split(' ', StringSplitOptions.RemoveEmptyEntries))
        {
            var longer = line.Length == 0 ? word : $"{line} {word}";
            if (line.Length == 0 || _lines.Count == MaxLines - 1 || Fits(handle, longer, room))
            {
                line = longer;
                continue;
            }

            _lines.Add(line);
            line = word;
        }

        _lines.Add(line);
        for (var i = 0; i < _lines.Count; i++)
        {
            var cut = _lines[i];
            while (cut.Length > 1 && !Fits(handle, cut, room))
            {
                cut = $"{cut.TrimEnd('…')[..^1].TrimEnd()}…";
            }

            _lines[i] = cut;
        }
    }

    private bool Fits(DrawingHandleScreen handle, string text, float room)
    {
        return handle.GetDimensions(_font, text, UIScale).X <= room;
    }
}
