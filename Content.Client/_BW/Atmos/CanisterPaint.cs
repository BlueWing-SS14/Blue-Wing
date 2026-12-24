// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Robust.Client.GameObjects;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Atmos;

/// <summary>
///     The side of a canister with the stripes of its paint, taken from the canister itself. Tells the factory paint and
///     not what is inside.
/// </summary>
public sealed class CanisterPaint : Control
{
    /// <summary>The belly of the canister on its sprite: one column of pixels, from here and down.</summary>
    private const int Column = 15;
    private const int Top = 16;
    private const int Rows = 13;

    private static readonly Color Grime = Color.FromHsv(new Vector4(0, 0, 0.62f, 1));

    private Texture? _paint;

    public CanisterPaint()
    {
        SetHeight = Rows * DevicePen.Cell;
        HorizontalExpand = true;
    }

    public void SetEntity(IEntityManager entities, EntityUid uid)
    {
        if (entities.TryGetComponent(uid, out SpriteComponent? sprite) && sprite.AllLayers.FirstOrDefault() is { } layer)
            _paint = layer.ActualRsi?.TryGetState(layer.RsiState, out var state) == true ? state.Frame0 : null;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        if (_paint is not { Width: 32, Height: 32 })
            return;

        handle.DrawTextureRectRegion(_paint, PixelSizeBox, UIBox2.FromDimensions(Column, Top, 1, Rows), Grime);

        var pen = new DevicePen(handle, UIScale);
        var width = Width / DevicePen.Cell;
        pen.Rect(0, 0, width, 1, DevicePalettes.Outline);
        pen.Rect(0, Rows - 1, width, 1, DevicePalettes.Outline);
        // Scratches down to the metal.
        foreach (var (x, y, length) in new[] { (0.07f, 4, 5), (0.23f, 9, 3), (0.41f, 3, 4), (0.68f, 8, 6), (0.86f, 5, 3) })
        {
            pen.Rect(MathF.Round(width * x), y, length, 1, DevicePalettes.SteelDark);
        }
    }
}
