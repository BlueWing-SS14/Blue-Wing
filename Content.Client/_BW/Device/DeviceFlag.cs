// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Content.Shared.CCVar;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Shared.Configuration;
using Robust.Shared.Timing;

namespace Content.Client._BW.Device;

/// <summary>
///     A striped tongue that jumps out of a slot when a protection has worked, and is gone when all is well.
/// </summary>
public sealed partial class DeviceFlag : Control
{
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IResourceCache _cache = default!;

    private const float SlotHeight = 3;

    private readonly StyleBoxTexture _stripes;
    private readonly Font _font;
    private float _position;
    private bool _drawn;

    public bool Raised;
    public string Text { get; set; } = string.Empty;

    public DeviceFlag()
    {
        IoCManager.InjectDependencies(this);
        _stripes = new StyleBoxTexture
        {
            Texture = _cache.GetTexture(DeviceStylesheet.DeviceRoot / "hazard.png"),
            Mode = StyleBoxTexture.StretchMode.Tile,
        };
        _font = _cache.GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
        SetSize = new Vector2(100, 34);
        HorizontalAlignment = HAlignment.Center;
        RectClipContent = true;
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        var target = Raised ? 1 : 0;
        if (!_drawn || _config.GetCVar(CCVars.ReducedMotion))
            _position = target;
        else
            _position = Math.Clamp(_position + (Raised ? 10 : -4) * args.DeltaSeconds, 0, 1);
        _drawn = true;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var width = Width / DevicePen.Cell;
        var length = Height / DevicePen.Cell - SlotHeight;
        if (_position > 0)
        {
            var slide = MathF.Round((_position - 1) * length);
            var top = SlotHeight + slide;
            _stripes.Draw(handle, UIBox2.FromDimensions(MathF.Round(4 * DevicePen.Cell * UIScale), MathF.Round(top * DevicePen.Cell * UIScale), MathF.Round((width - 8) * DevicePen.Cell * UIScale), MathF.Round(length * DevicePen.Cell * UIScale)), UIScale);
            pen.Rect(7, top, width - 14, length - 2, DevicePalettes.HandleRed);
            pen.Text(_font, Text, width / 2, top + length / 2 - 1, DevicePalettes.Paper);
        }

        pen.Part(2, 0, width - 4, SlotHeight, DevicePalettes.Bakelite, DevicePalettes.SteelDark);
    }
}
