// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Content.Shared.CCVar;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Configuration;
using Robust.Shared.Timing;

namespace Content.Client._BW.Fax;

/// <summary>
///     The paper feed on top of a fax. The sheet inside sticks out of it, a click pulls the sheet out or puts in the one
///     from the hand.
/// </summary>
public sealed partial class FaxPaperFeed : BaseButton
{
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IResourceCache _cache = default!;

    private const float SlotHeight = 28;
    /// <summary>From the top of the slot to the gap that the paper comes out of.</summary>
    private const float Mouth = 14;
    private const float Raised = 88;
    private const float FeedTime = 1.1f;

    private readonly StyleBoxTexture _slot;
    private readonly Texture _sheet;
    private readonly Label _hint;

    private float _visible;
    private float _feeding;

    private bool _hasPaper;

    public bool HasPaper
    {
        get => _hasPaper;
        set
        {
            _hasPaper = value;
            _hint.Visible = !value;
            ToolTip = Loc.GetString(value ? "bw-device-fax-take" : "bw-device-fax-insert");
        }
    }

    public FaxPaperFeed()
    {
        IoCManager.InjectDependencies(this);

        _slot = new StyleBoxTexture { Texture = _cache.GetTexture(DeviceStylesheet.DeviceRoot / "feed_slot.png") };
        _slot.SetPatchMargin(StyleBox.Margin.Horizontal, 10);
        _sheet = _cache.GetTexture(DeviceStylesheet.DeviceRoot / "fax_sheet.png");

        MouseFilter = MouseFilterMode.Stop;
        MinHeight = 108;
        AddChild(_hint = new Label
        {
            Text = Loc.GetString("bw-device-fax-insert"),
            StyleClasses = { DeviceClass.Marking },
            HorizontalAlignment = HAlignment.Center,
            VerticalAlignment = VAlignment.Center,
            Margin = new Thickness(0, 0, 0, SlotHeight),
        });
        HasPaper = false;
    }

    /// <summary>The rollers run the sheet through and back.</summary>
    public void Feed()
    {
        if (HasPaper && !_config.GetCVar(CCVars.ReducedMotion))
            _feeding = FeedTime;
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        _feeding = Math.Max(0, _feeding - args.DeltaSeconds);
        var target = !HasPaper ? 0 : _feeding > FeedTime * 0.35f ? 14 : IsHovered ? Raised + 4 : Raised;
        if (_config.GetCVar(CCVars.ReducedMotion))
        {
            _visible = target;
            return;
        }

        // Rollers move at one speed, a hand is quicker.
        var step = args.DeltaSeconds * (_feeding > 0 ? 130 : 320);
        _visible = _visible < target ? Math.Min(target, _visible + step) : Math.Max(target, _visible - step);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var scale = UIScale;
        var top = Height - SlotHeight;
        _slot.Modulate = IsHovered ? new Color(1.12f, 1.12f, 1.12f) : Color.White;
        _slot.Draw(handle, UIBox2.FromDimensions(0, top * scale, PixelWidth, SlotHeight * scale), scale);

        // Whole texture pixels only, or the printed lines crawl.
        var visible = MathF.Floor(_visible / 2) * 2;
        if (visible <= 0)
            return;

        var left = MathF.Round((Width - _sheet.Width) / 2);
        var box = UIBox2.FromDimensions(left, top + Mouth - visible, _sheet.Width, visible);
        handle.DrawTextureRectRegion(_sheet,
            new UIBox2(box.TopLeft * scale, box.BottomRight * scale),
            UIBox2.FromDimensions(Vector2.Zero, new Vector2(_sheet.Width, visible)),
            DevicePalettes.Paper);
    }
}
