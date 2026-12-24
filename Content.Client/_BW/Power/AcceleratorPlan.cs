// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Content.Shared.Singularity.Components;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Power;

/// <summary>
///     The assembly plate of a particle accelerator: a steel sheet with a numbered seat for every part. A part that has
///     been found lies in its seat, the seat of a missing one is empty and hatched.
/// </summary>
public sealed class AcceleratorPlan : Control
{
    private const float Side = 32;
    private const float Gap = 3;
    private const float PlateWidth = 112;
    private const float PlateHeight = 160;

    private readonly StyleBoxTexture _plate;
    private readonly Font _font;
    private readonly Part[] _parts;

    public AcceleratorPlan()
    {
        var cache = IoCManager.Resolve<IResourceCache>();
        _plate = new StyleBoxTexture
        {
            Texture = cache.GetTexture(DeviceStylesheet.DeviceRoot / "maker_plate.png"),
            Mode = StyleBoxTexture.StretchMode.Tile,
            // Such a big sheet would shine brighter than anything around it.
            Modulate = DevicePalettes.Paper,
        };
        _plate.SetPatchMargin(StyleBox.Margin.All, 10);
        _font = cache.GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
        SetSize = new Vector2(PlateWidth, PlateHeight) * DevicePen.Cell;

        _parts =
        [
            Add(cache, 0, "end-cap", 1, 0),
            Add(cache, 1, "control-box", 0, 1),
            Add(cache, 2, "fuel-chamber", 1, 1),
            Add(cache, 3, "power-box", 1, 2),
            Add(cache, 4, "emitter-starboard", 0, 3),
            Add(cache, 5, "emitter-fore", 1, 3),
            Add(cache, 6, "emitter-port", 2, 3),
        ];
        _parts[1].Present = true;
    }

    private Part Add(IResourceCache cache, int index, string name, int column, int row)
    {
        var file = name.Replace('-', '_');
        var part = new Part
        {
            Number = index + 1,
            Name = Loc.GetString($"bw-device-pa-part-{name}"),
            Seat = cache.GetTexture(DeviceStylesheet.DeviceRoot / $"pa_{file}_seat.png"),
            Piece = cache.GetTexture(DeviceStylesheet.DeviceRoot / $"pa_{file}.png"),
            Position = new Vector2(
                (PlateWidth - Side * 3 - Gap * 2) / 2 + column * (Side + Gap),
                9 + row * (Side + Gap)),
        };
        return part;
    }

    public void Update(ParticleAcceleratorUIState state)
    {
        _parts[0].Present = state.EndCapExists;
        _parts[2].Present = state.FuelChamberExists;
        _parts[3].Present = state.PowerBoxExists;
        _parts[4].Present = state.EmitterStarboardExists;
        _parts[5].Present = state.EmitterForeExists;
        _parts[6].Present = state.EmitterPortExists;

        ToolTip = string.Join('\n', _parts.Select(part =>
            Loc.GetString(part.Present ? "bw-device-pa-part-present" : "bw-device-pa-part-missing", ("number", part.Number), ("part", part.Name))));
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        _plate.Draw(handle, PixelSizeBox, UIScale);
        var pen = new DevicePen(handle, UIScale);

        // The axis of the beam, scribed through the whole assembly, with the way it goes at the end.
        var axis = MathF.Floor(PlateWidth / 2);
        for (var y = 6f; y < PlateHeight - 12; y += 4)
        {
            pen.Rect(axis, y, 1, 2, DevicePalettes.InkDim);
        }

        for (var i = 0; i < 4; i++)
        {
            pen.Rect(axis - 3 + i, PlateHeight - 11 + i, 7 - i * 2, 1, DevicePalettes.InkDim);
        }

        foreach (var part in _parts)
        {
            // A light lower edge, as of anything pressed into metal.
            pen.Texture(part.Seat, part.Position.X, part.Position.Y + 1, DevicePalettes.Paper);
            pen.Texture(part.Present ? part.Piece : part.Seat, part.Position.X, part.Position.Y);

            Stamp(pen, part);
        }
    }

    /// <summary>
    ///     The number of a part next to its seat: beside those that stand on the axis, over the rest.
    /// </summary>
    private void Stamp(DevicePen pen, Part part)
    {
        var (x, y) = part.Number switch
        {
            1 or 4 => (part.Position.X + Side + 8, part.Position.Y + 10),
            3 => (part.Position.X + Side + 8, part.Position.Y + 16),
            6 => (part.Position.X + Side / 2 + 10, part.Position.Y + Side + 6),
            _ => (part.Position.X + Side / 2, part.Position.Y - 3),
        };
        pen.Text(_font, part.Number.ToString(), x, y + 1, DevicePalettes.Paper);
        pen.Text(_font, part.Number.ToString(), x, y, DevicePalettes.Ink);
    }

    private sealed class Part
    {
        public int Number;
        public string Name = string.Empty;
        public Texture Seat = default!;
        public Texture Piece = default!;
        public Vector2 Position;
        public bool Present;
    }
}
