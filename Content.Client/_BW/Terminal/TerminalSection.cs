// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Terminal;

/// <summary>
///     A framed part of a console screen with its title set into the top line, like a text-mode dialog.
///     Children fill the frame, so give it one container.
/// </summary>
public sealed class TerminalSection : Container
{
    private const float TitleIndent = 10;
    private const float TitleGap = 6;
    private const float PadX = 10;
    private const float PadTop = 4;
    private const float PadBottom = 8;

    private readonly Label _title;

    /// <summary>Colour of the frame.</summary>
    public Color LineColor { get; set; } = TerminalPalette.Line;

    public string? Title
    {
        get => _title.Text;
        // Many upstream names come with a colon that a frame does not need.
        set => _title.Text = value?.TrimEnd(' ', ':');
    }

    public TerminalSection()
    {
        _title = new Label { StyleClasses = { TerminalClass.Title }, ClipText = true };
        AddChild(_title);
    }

    protected override Vector2 MeasureOverride(Vector2 availableSize)
    {
        _title.Measure(new Vector2(Math.Max(0, availableSize.X - 2 * (TitleIndent + TitleGap)), availableSize.Y));
        var top = _title.DesiredSize.Y;
        var pad = new Vector2(2 * PadX, top + PadTop + PadBottom);
        var inner = Vector2.Max(Vector2.Zero, availableSize - pad);

        var size = Vector2.Zero;
        foreach (var child in Children)
        {
            if (child == _title)
                continue;
            child.Measure(inner);
            size = Vector2.Max(size, child.DesiredSize);
        }

        return size + pad;
    }

    protected override Vector2 ArrangeOverride(Vector2 finalSize)
    {
        var top = _title.DesiredSize.Y;
        var titleX = TitleIndent + TitleGap;
        var titleWidth = Math.Min(MeasureTitle(), Math.Max(0, finalSize.X - 2 * titleX));
        _title.Arrange(UIBox2.FromDimensions(new Vector2(titleX, 0), new Vector2(titleWidth, top)));

        var bodyTop = top + PadTop;
        var body = new UIBox2(PadX, bodyTop, Math.Max(PadX, finalSize.X - PadX), Math.Max(bodyTop, finalSize.Y - PadBottom));
        foreach (var child in Children)
        {
            if (child != _title)
                child.Arrange(body);
        }

        return finalSize;
    }

    /// <summary>A clipped label asks for no width, so the text is measured by hand.</summary>
    private float MeasureTitle()
    {
        if (string.IsNullOrEmpty(_title.Text) || !_title.TryGetStyleProperty<Font>(Label.StylePropertyFont, out var font))
            return 0;

        var width = 0f;
        foreach (var rune in _title.Text.EnumerateRunes())
        {
            width += font.GetCharMetrics(rune, 1)?.Advance ?? 0;
        }

        return width + 1;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        var line = Math.Max(1, MathF.Round(UIScale));
        var y = MathF.Round(_title.PixelHeight / 2f);
        var (w, h) = ((float) PixelWidth, (float) PixelHeight);

        handle.DrawRect(new UIBox2(0, y, line, h), LineColor);
        handle.DrawRect(new UIBox2(w - line, y, w, h), LineColor);
        handle.DrawRect(new UIBox2(0, h - line, w, h), LineColor);

        if (string.IsNullOrEmpty(_title.Text))
        {
            handle.DrawRect(new UIBox2(0, y, w, y + line), LineColor);
            return;
        }

        var gap = TitleGap * UIScale;
        handle.DrawRect(new UIBox2(0, y, _title.PixelPosition.X - gap, y + line), LineColor);
        handle.DrawRect(new UIBox2(_title.PixelPosition.X + _title.PixelWidth + gap, y, w, y + line), LineColor);
    }
}
