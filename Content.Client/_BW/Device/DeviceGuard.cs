// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Timing;

namespace Content.Client._BW.Device;

/// <summary>
///     A hinged cover over a dangerous key. The first click swings it up, the second one reaches the key. It falls shut
///     by itself after a few seconds. Do not put it on things that are needed in a hurry.
/// </summary>
/// <remarks>
///     Only guards against a slip of the hand. The server still has to check who may press what.
/// </remarks>
public sealed class DeviceGuard : Container
{
    /// <summary>How long the cover stays up when the mouse is not over it.</summary>
    private const float OpenTime = 4;

    private readonly Cover _cover;
    private float _left;
    private bool _guarded = true;

    /// <summary>Whether there is anything to guard now. Without it the cover stays up.</summary>
    public bool Guarded
    {
        get => _guarded;
        set
        {
            if (_guarded == value)
                return;

            _guarded = value;
            SetOpen(!value);
        }
    }

    public DeviceGuard()
    {
        _cover = new Cover { ToolTip = Loc.GetString("bw-device-guard") };
        _cover.OnPressed += _ =>
        {
            SetOpen(true);
            UserInterfaceManager.GetUIController<DeviceSoundUIController>().Play(DeviceSound.Guard);
        };
        AddChild(_cover);
    }

    protected override void ChildAdded(Control newChild)
    {
        base.ChildAdded(newChild);

        // The cover is above whatever it covers.
        if (newChild != _cover)
            _cover.SetPositionLast();
    }

    private void SetOpen(bool open)
    {
        _left = OpenTime;
        _cover.Open = open;
        // An open cover is out of the way of the mouse.
        _cover.MouseFilter = open ? MouseFilterMode.Ignore : MouseFilterMode.Stop;
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        if (!_guarded || !_cover.Open)
            return;

        if (UserInterfaceManager.CurrentlyHovered is { } hovered && IsAncestorOf(hovered))
        {
            _left = OpenTime;
            return;
        }

        _left -= args.DeltaSeconds;
        if (_left <= 0)
            SetOpen(false);
    }

    private bool IsAncestorOf(Control control)
    {
        for (var parent = control; parent != null; parent = parent.Parent)
        {
            if (parent == this)
                return true;
        }

        return false;
    }

    private sealed class Cover : BaseButton
    {
        private readonly StyleBoxTexture _shut;
        private readonly StyleBoxTexture _raised;

        public bool Open;

        public Cover()
        {
            var cache = IoCManager.Resolve<IResourceCache>();
            _shut = new StyleBoxTexture { Texture = cache.GetTexture(DeviceStylesheet.DeviceRoot / "guard.png") };
            _shut.SetPatchMargin(StyleBox.Margin.All, 4);
            _raised = new StyleBoxTexture { Texture = cache.GetTexture(DeviceStylesheet.DeviceRoot / "guard_open.png") };
            _raised.SetPatchMargin(StyleBox.Margin.All, 4);
            MuteSounds = true;
            MouseFilter = MouseFilterMode.Stop;
        }

        protected override void Draw(DrawingHandleScreen handle)
        {
            base.Draw(handle);

            if (!Open)
            {
                _shut.Modulate = IsHovered ? Color.White : new Color(0.85f, 0.85f, 0.85f);
                _shut.Draw(handle, PixelSizeBox, UIScale);
                return;
            }

            // Seen edge on, above the key.
            var height = MathF.Round(8 * UIScale);
            _raised.Draw(handle, UIBox2.FromDimensions(0, -height, PixelWidth, height), UIScale);
        }
    }
}
