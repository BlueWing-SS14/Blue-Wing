// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Device;

/// <summary>
///     A fader that sets a limit, with a pointer under it that shows how much really passes.
/// </summary>
public sealed class DeviceLimiter : BoxContainer
{
    private readonly Label _title;
    private readonly DeviceDrum _drum;
    private readonly Slider _slider;
    private readonly PointerScale _scale;
    private bool _updating;

    public string? Title
    {
        get => _title.Text;
        set => _title.Text = value;
    }

    /// <summary>The user has moved the limit.</summary>
    public event Action<float>? OnLimit;

    public DeviceLimiter()
    {
        Orientation = LayoutOrientation.Vertical;
        SeparationOverride = 2;
        var top = new BoxContainer { Orientation = LayoutOrientation.Horizontal, SeparationOverride = 8 };
        top.AddChild(_title = new Label { StyleClasses = { DeviceClass.Marking }, HorizontalExpand = true, VerticalAlignment = VAlignment.Center });
        top.AddChild(_drum = new DeviceDrum { Digits = 3, Decimals = 1 });
        AddChild(top);
        AddChild(_slider = new Slider());
        AddChild(_scale = new PointerScale());

        _slider.OnValueChanged += _ =>
        {
            _drum.Value = _slider.Value / 1000;
            if (!_updating)
                OnLimit?.Invoke(_slider.Value);
        };
    }

    /// <summary>
    ///     All in watts.
    /// </summary>
    public void Update(float min, float max, float limit, float actual)
    {
        _updating = true;
        _slider.MaxValue = max;
        _slider.MinValue = min;
        _slider.Value = limit;
        _updating = false;
        _drum.Value = limit / 1000;
        _scale.At = max > min ? Math.Clamp((actual - min) / (max - min), 0, 1) : 0;
    }

    private sealed class PointerScale : Control
    {
        /// <summary>Half of the grabber of the fader, its middle never gets closer to the end.</summary>
        private const float Inset = 6;

        private const int Ticks = 10;

        private float _shown;
        public float At;

        public PointerScale()
        {
            MinHeight = 20;
            HorizontalExpand = true;
        }

        protected override void FrameUpdate(Robust.Shared.Timing.FrameEventArgs args)
        {
            base.FrameUpdate(args);
            _shown = MathHelper.Lerp(_shown, At, Math.Min(1, args.DeltaSeconds * 8));
        }

        protected override void Draw(DrawingHandleScreen handle)
        {
            base.Draw(handle);

            var pen = new DevicePen(handle, UIScale);
            var length = Width / DevicePen.Cell - Inset;
            for (var i = 0; i <= Ticks; i++)
            {
                pen.Rect(MathF.Round(Inset / 2 + length * i / Ticks), 0, 1, i % 5 == 0 ? 4 : 2, DevicePalettes.TextDim);
            }

            // A brass arrow that points up at the slot.
            var x = MathF.Round(Inset / 2 + length * _shown);
            for (var row = 0; row < 4; row++)
            {
                pen.Rect(x - row, 3 + row, 1 + row * 2, 1, DevicePalettes.CopperLight);
            }
            pen.Rect(x - 3, 7, 7, 2, DevicePalettes.Copper);
        }
    }
}
