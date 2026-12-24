// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.Resources;
using Content.Client.Stylesheets;
using Content.Shared.CCVar;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Configuration;
using Robust.Shared.Timing;

namespace Content.Client._BW.Device;

/// <summary>
///     A roller blind in front of a counter that has nothing to count. Says why on a plate.
/// </summary>
public sealed partial class DeviceShutter : Container
{
    private readonly Blind _blind;

    public bool Closed
    {
        get => _blind.Closed;
        set => _blind.Closed = value;
    }

    public string Text
    {
        get => _blind.Text;
        set => _blind.Text = value;
    }

    public DeviceShutter()
    {
        HorizontalAlignment = HAlignment.Center;
        VerticalAlignment = VAlignment.Center;
        AddChild(_blind = new Blind());
    }

    protected override void ChildAdded(Control newChild)
    {
        base.ChildAdded(newChild);

        // The blind is in front of whatever it covers.
        if (newChild != _blind)
            _blind.SetPositionLast();
    }

    private sealed partial class Blind : Control
    {
        [Dependency] private IConfigurationManager _config = default!;
        [Dependency] private IResourceCache _cache = default!;

        private readonly StyleBoxTexture _slats;
        private readonly Font _font;

        private bool _shown;
        private float _position;

        public bool Closed;
        public string Text = string.Empty;

        public Blind()
        {
            IoCManager.InjectDependencies(this);
            _slats = new StyleBoxTexture
            {
                Texture = _cache.GetTexture(DeviceStylesheet.DeviceRoot / "shutter.png"),
                Mode = StyleBoxTexture.StretchMode.Tile,
            };
            _font = _cache.GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
            RectClipContent = true;
            MouseFilter = MouseFilterMode.Ignore;
        }

        protected override void FrameUpdate(FrameEventArgs args)
        {
            base.FrameUpdate(args);

            var target = Closed ? 1 : 0;
            // It does not roll when the window has just been opened.
            if (!_shown || _config.GetCVar(CCVars.ReducedMotion))
                _position = target;
            else if (_position < target)
                _position = Math.Min(target, _position + args.DeltaSeconds * 4);
            else
                _position = Math.Max(target, _position - args.DeltaSeconds * 4);
            _shown = true;
        }

        protected override void Draw(DrawingHandleScreen handle)
        {
            base.Draw(handle);

            if (_position <= 0)
                return;

            var bottom = MathF.Round(PixelHeight * _position);
            _slats.Draw(handle, UIBox2.FromDimensions(0, bottom - PixelHeight, PixelWidth, PixelHeight), UIScale);

            var size = handle.GetDimensions(_font, Text, UIScale);
            var middle = bottom - PixelHeight / 2f;
            var plate = UIBox2.FromDimensions(MathF.Round((PixelWidth - size.X) / 2 - 5 * UIScale),
                MathF.Round(middle - size.Y / 2 - UIScale),
                size.X + MathF.Round(10 * UIScale),
                size.Y + MathF.Round(2 * UIScale));
            handle.DrawRect(plate, DevicePalettes.Header);
            handle.DrawString(_font, new System.Numerics.Vector2(plate.Left + MathF.Round(5 * UIScale), plate.Top + MathF.Round(UIScale)), Text, UIScale, DevicePalettes.Text);
            handle.DrawRect(new UIBox2(0, bottom - MathF.Round(2 * UIScale), PixelWidth, bottom), DevicePalettes.Header);
        }
    }
}
