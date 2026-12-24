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
///     A red tongue that slides out of its slot between two guides when a protection has worked, and sits inside when
///     all is well.
/// </summary>
public sealed partial class DeviceFlag : Control
{
    [Dependency] private IConfigurationManager _config = default!;
    [Dependency] private IResourceCache _cache = default!;

    private const float SlotHeight = 6;

    /// <summary>The end of the tongue that is seen in the slot when it is in.</summary>
    private const float Lip = 2;

    private readonly Font _font;
    private float _position;
    private bool _drawn;

    public bool Raised;
    public string Text { get; set; } = string.Empty;

    public DeviceFlag()
    {
        IoCManager.InjectDependencies(this);
        _font = _cache.GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
        SetSize = new Vector2(128, 42);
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
        var height = Height / DevicePen.Cell;
        var length = height - SlotHeight - 2;

        // The recess, polished by the tongue, and the guides on its sides.
        pen.Rect(4, 1, width - 8, height - 1, DevicePalettes.Outline);
        pen.Rect(6, SlotHeight, width - 12, length, DevicePalettes.Well);
        pen.Rect(8, SlotHeight + 1, 1, length - 2, DevicePalettes.Key.PressedElement);
        pen.Rect(width - 9, SlotHeight + 3, 1, length - 5, DevicePalettes.Key.PressedElement);

        var top = SlotHeight - MathF.Round((1 - _position) * (length - 1 - Lip));
        pen.Rect(7, top, width - 14, length - 1, DevicePalettes.Outline);
        pen.Rect(8, top, width - 16, length - 4, DevicePalettes.HandleRed);
        pen.Rect(8, top + length - 5, width - 16, 1, DevicePalettes.HandleRedLight);
        // The pale backing sticks out from under the paint.
        pen.Rect(8, top + length - 4, width - 16, 2, DevicePalettes.Paper);
        if (_position > 0)
            pen.Text(_font, Text, width / 2, top + length / 2 - 3, DevicePalettes.Paper);

        Guide(pen, 2, height);
        Guide(pen, width - 6, height);
        pen.Part(0, 0, width, SlotHeight, DevicePalettes.SteelDark, DevicePalettes.Steel);
        pen.Rect(7, SlotHeight - 2, width - 14, 1, DevicePalettes.Outline);
        pen.Rect(3, 2, 2, 2, DevicePalettes.Outline);
        pen.Rect(width - 5, 2, 2, 2, DevicePalettes.Outline);
    }

    private static void Guide(DevicePen pen, float x, float height)
    {
        pen.Part(x, SlotHeight - 1, 4, height - SlotHeight + 1, DevicePalettes.SteelDark, DevicePalettes.Steel);
        pen.Rect(x + 1, SlotHeight, 1, height - SlotHeight - 1, DevicePalettes.Steel);
    }
}
