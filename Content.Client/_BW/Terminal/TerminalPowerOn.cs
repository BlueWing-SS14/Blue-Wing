// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Shared.Timing;

namespace Content.Client._BW.Terminal;

/// <summary>
///     The picture tube warming up: a line runs across the dark glass, opens into a lit screen, the light dies down.
///     Plays once over the screen of a <see cref="TerminalWindow"/> and does not get in the way of the mouse.
/// </summary>
public sealed class TerminalPowerOn : Control
{
    private const float LineTime = 0.09f;
    private const float OpenTime = 0.13f;
    private const float FadeTime = 0.28f;

    /// <summary>Strength of the flash. Blending is linear, so this already looks like half of the full brightness.</summary>
    private const float Flash = 0.18f;

    /// <summary>Building a big window takes a long frame, it must not swallow the animation.</summary>
    private const float MaxStep = 1 / 30f;

    private readonly Control _screen;
    private float _time;

    /// <param name="screen">Contents of the screen. The glass goes a little further than that.</param>
    public TerminalPowerOn(Control screen)
    {
        _screen = screen;
        MouseFilter = MouseFilterMode.Ignore;
        Visible = false;
    }

    public void Play()
    {
        _time = 0;
        Visible = true;
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        if (!Visible)
            return;

        _time += Math.Min(args.DeltaSeconds, MaxStep);
        if (_time >= LineTime + OpenTime + FadeTime)
            Visible = false;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var topLeft = _screen.GlobalPixelPosition - GlobalPixelPosition;
        var glass = UIBox2.FromDimensions(topLeft, _screen.PixelSize);
        glass = new UIBox2(glass.Left - 10 * UIScale, glass.Top - 4 * UIScale, glass.Right + 10 * UIScale, glass.Bottom + 10 * UIScale);

        var middle = MathF.Round(glass.Center.Y);
        var line = MathF.Max(1, MathF.Round(UIScale));

        if (_time < LineTime)
        {
            var half = glass.Width / 2 * EaseOut(_time / LineTime);
            handle.DrawRect(glass, TerminalPalette.Glass);
            handle.DrawRect(new UIBox2(glass.Center.X - half, middle - line, glass.Center.X + half, middle + line), TerminalPalette.Bright);
            return;
        }

        var open = EaseOut(Math.Min((_time - LineTime) / OpenTime, 1));
        var top = MathF.Round(MathHelper.Lerp(middle, glass.Top, open));
        var bottom = MathF.Round(MathHelper.Lerp(middle, glass.Bottom, open));
        var fade = Math.Clamp((_time - LineTime - OpenTime) / FadeTime, 0, 1);

        handle.DrawRect(new UIBox2(glass.Left, top, glass.Right, bottom), TerminalPalette.Text.WithAlpha(Flash * (1 - fade) * (1 - fade)));
        if (open >= 1)
            return;

        handle.DrawRect(new UIBox2(glass.Left, glass.Top, glass.Right, top), TerminalPalette.Glass);
        handle.DrawRect(new UIBox2(glass.Left, bottom, glass.Right, glass.Bottom), TerminalPalette.Glass);
        handle.DrawRect(new UIBox2(glass.Left, top - line, glass.Right, top + line), TerminalPalette.Bright);
        handle.DrawRect(new UIBox2(glass.Left, bottom - line, glass.Right, bottom + line), TerminalPalette.Bright);
    }

    private static float EaseOut(float value) => 1 - (1 - value) * (1 - value);
}
