using System.Numerics;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;

namespace Content.Client._BW.NanoParty;

public sealed class BroadcastTestCard : Control
{
    private static readonly Color[] Bars =
    [
        DevicePalettes.Paper,
        DevicePalettes.FuelLight,
        DevicePalettes.BandAtmos,
        DevicePalettes.BandService,
        DevicePalettes.BandScience,
        DevicePalettes.HandleRed,
        DevicePalettes.Housing,
    ];

    private readonly Font _small = BroadcastStyle.GetFont(12);
    private readonly Font _title = BroadcastStyle.GetFont(24);
    private readonly Font _name = BroadcastStyle.GetFont(48);
    private string _winner = string.Empty;

    public string? LastWinner
    {
        set => _winner = value == null ? string.Empty : Loc.GetString("nanoparty-screen-last-winner", ("name", value));
    }

    public BroadcastTestCard()
    {
        MouseFilter = MouseFilterMode.Ignore;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var size = (Vector2) PixelSize;
        var center = size / 2;
        var cell = size.Y / 12;
        handle.DrawRect(PixelSizeBox, DevicePalettes.Plate);
        for (var x = center.X % cell; x < size.X; x += cell)
        {
            Fill(handle, x - UIScale, 0, UIScale * 2, size.Y, DevicePalettes.SteelDark);
        }

        for (var y = 0f; y < size.Y; y += cell)
        {
            Fill(handle, 0, y - UIScale, size.X, UIScale * 2, DevicePalettes.SteelDark);
        }

        handle.DrawCircle(center, cell * 5.3f, DevicePalettes.Paper);
        handle.DrawCircle(center, cell * 5.3f - UIScale * 3, DevicePalettes.Housing);

        var width = cell * 7.6f;
        var left = center.X - width / 2;
        for (var i = 0; i < Bars.Length; i++)
        {
            Fill(handle, left + width / Bars.Length * i, center.Y - cell * 2.9f, width / Bars.Length + 1, cell * 1.5f, Bars[i]);
        }

        for (var i = 0; i < 6; i++)
        {
            var shade = 0.05f + 0.13f * i;
            Fill(handle, left + width / 6 * i, center.Y + cell * 1.4f, width / 6 + 1, cell * 0.9f, new Color(shade, shade, shade));
        }

        Fill(handle, center.X - cell * 5, center.Y - cell * 1.1f, cell * 10, cell * 2.2f, DevicePalettes.Outline);
        Write(handle, _name, "NanoParty", center.Y - cell * 1.05f, DevicePalettes.Paper);
        Write(handle, _small, Loc.GetString("nanoparty-screen-no-show-hint"), center.Y + cell * 0.45f, DevicePalettes.Text);
        Write(handle, _title, Loc.GetString("nanoparty-screen-no-show"), center.Y + cell * 2.6f, DevicePalettes.FuelLight);
        if (_winner.Length > 0)
            Write(handle, _small, _winner, center.Y + cell * 3.6f, DevicePalettes.Text);
    }

    private void Write(DrawingHandleScreen handle, Font font, string text, float y, Color color)
    {
        var width = handle.GetDimensions(font, text, UIScale).X;
        handle.DrawString(font, new Vector2(MathF.Floor((PixelWidth - width) / 2), MathF.Floor(y)), text, UIScale, color);
    }

    private static void Fill(DrawingHandleScreen handle, float x, float y, float width, float height, Color color)
    {
        handle.DrawRect(UIBox2.FromDimensions(x, y, width, height), color);
    }
}
