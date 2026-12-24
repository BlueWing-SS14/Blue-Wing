// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Screen;

/// <summary>
///     The stages of growth of a plant in a row, from its own sprites. The present one is in a frame. For a seed there is
///     no present one, the row is only for reference and dimmer.
/// </summary>
public sealed class PlantStages : Control
{
    private const float Largest = 64;

    private readonly List<Texture> _stages = new();

    /// <summary>From 1, or 0 when it is not a growing plant.</summary>
    public int Current { get; set; }

    public PlantStages()
    {
        HorizontalExpand = true;
        SetHeight = Largest + 8;
        MouseFilter = MouseFilterMode.Ignore;
    }

    /// <summary>False when there are no such sprites, there is nothing to show then.</summary>
    public bool SetPlant(RSI? rsi, int count)
    {
        _stages.Clear();
        for (var i = 1; i <= count; i++)
        {
            if (rsi != null && rsi.TryGetState($"stage-{i}", out var state))
                _stages.Add(state.Frame0);
        }

        return _stages.Count == count && count > 0;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        if (_stages.Count == 0)
            return;

        var pen = new DevicePen(handle, UIScale);
        var width = MathF.Floor(Width / DevicePen.Cell);
        var step = MathF.Floor(MathF.Min(width / _stages.Count, Largest / DevicePen.Cell + 4));
        var size = MathF.Min(step - 4, Largest / DevicePen.Cell);
        var left = MathF.Floor((width - step * _stages.Count) / 2);
        var ground = Largest / DevicePen.Cell + 1;
        pen.Rect(left, ground, step * _stages.Count, 1, DevicePalettes.PhosphorDim);
        for (var i = 0; i < _stages.Count; i++)
        {
            var x = left + i * step;
            var at = new Vector2(x + 2, ground - size) * DevicePen.Cell * UIScale;
            handle.DrawTextureRect(_stages[i], UIBox2.FromDimensions(at, new Vector2(size, size) * DevicePen.Cell * UIScale),
                Color.White.WithAlpha(Current == 0 ? 0.6f : i < Current ? 1 : 0.4f));
            if (i + 1 == Current)
                ScreenFrame.Draw(pen, x, ground - size - 1, step, size + 4, DevicePalettes.Phosphor, false);
        }
    }
}
