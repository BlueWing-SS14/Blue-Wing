// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;

namespace Content.Client._BW.Screen;

/// <summary>
///     A long identifier in groups of four signs, each sign in a cell of its own, so that two of them may be compared
///     by eye. Only the look is changed, <see cref="Code"/> is kept as it is.
/// </summary>
public sealed class CodeLine : Control
{
    private const int Group = 4;
    private const float Cell = 10;
    private const float Gap = 8;
    private const float Row = 18;
    private const float GroupWidth = Group * Cell + Gap;

    private readonly Font _font;
    private readonly string[] _signs;

    public readonly string Code;

    public CodeLine(string code)
    {
        Code = code;
        ToolTip = code;
        MouseFilter = MouseFilterMode.Pass;
        HorizontalExpand = true;
        _font = IoCManager.Resolve<IResourceCache>().GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);
        _signs = new string[code.Length];
        for (var i = 0; i < code.Length; i++)
        {
            _signs[i] = code[i].ToString();
        }
    }

    private static int InRow(float width) => Math.Max(1, (int) ((width + Gap) / GroupWidth));

    private int Groups => (_signs.Length + Group - 1) / Group;

    protected override Vector2 MeasureOverride(Vector2 availableSize)
    {
        var inRow = Math.Min(InRow(availableSize.X), Math.Max(1, Groups));
        return new Vector2(inRow * GroupWidth - Gap, MathF.Ceiling(Groups / (float) inRow) * Row);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var inRow = InRow(Width);
        for (var i = 0; i < _signs.Length; i++)
        {
            var group = i / Group;
            var x = group % inRow * GroupWidth + (i % Group + 0.5f) * Cell;
            var y = (group / inRow + 0.5f) * Row;
            pen.Text(_font, _signs[i], x / DevicePen.Cell, y / DevicePen.Cell, DevicePalettes.Phosphor);
        }
    }
}
