// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Screen;

/// <summary>
///     One step of a program. A step that is done has a tick, the present one stands in corner brackets.
/// </summary>
public sealed class ProgramStep : BoxContainer
{
    public enum StepState : byte
    {
        /// <summary>The program is not running.</summary>
        Listed,
        Done,
        Present,
        Waiting,
    }

    private static readonly string[] Tick =
    [
        "......#",
        ".....##",
        "#...##.",
        "##.##..",
        ".###...",
        "..#....",
    ];

    private readonly Label _number = new() { StyleClasses = { DeviceClass.ReadoutGreen } };
    private readonly Label _title = new() { StyleClasses = { DeviceClass.ReadoutGreen }, HorizontalExpand = true, ClipText = true };

    private StepState _state = StepState.Listed;

    public ProgramStep()
    {
        SeparationOverride = 8;
        SetHeight = 26;
        MouseFilter = MouseFilterMode.Pass;
        Margin = new Thickness(0, 1);
        AddChild(new Control { SetWidth = 20 });
        AddChild(_number);
        AddChild(_title);
        AddChild(new Control { SetWidth = 4 });
    }

    public void Set(int number, string title, StepState state)
    {
        _state = state;
        _number.Text = $"{number:00}";
        _title.Text = ToolTip = title;
        _number.FontColorOverride = _title.FontColorOverride = state is StepState.Done or StepState.Waiting ? DevicePalettes.PhosphorSoft : null;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        var width = MathF.Floor(Width / DevicePen.Cell);
        var height = MathF.Floor(Height / DevicePen.Cell);
        switch (_state)
        {
            case StepState.Done:
                ScreenFrame.Picture(pen, Tick, 2, 3, DevicePalettes.PhosphorSoft);
                break;
            case StepState.Present:
                foreach (var x in new[] { 0f, width - 1 })
                {
                    pen.Rect(x, 0, 1, height, DevicePalettes.Phosphor);
                    pen.Rect(x > 0 ? width - 4 : 0, 0, 4, 1, DevicePalettes.Phosphor);
                    pen.Rect(x > 0 ? width - 4 : 0, height - 1, 4, 1, DevicePalettes.Phosphor);
                }

                // The same head as on the line from the program.
                for (var i = 0; i < 4; i++)
                {
                    pen.Rect(4 + i, 3 + i, 1, height - 6 - 2 * i, DevicePalettes.Phosphor);
                }

                break;
        }
    }
}

/// <summary>
///     The line from the chosen program to its steps. Stands between the two lists.
/// </summary>
public sealed class ProgramLink : Control
{
    /// <summary>The key of the chosen program, and the part of the list that is seen.</summary>
    public Control? Program;
    public Control? List;

    public ProgramLink()
    {
        SetWidth = 24;
        MouseFilter = MouseFilterMode.Ignore;
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        if (Program is not { VisibleInTree: true } program || List == null)
            return;

        var pen = new DevicePen(handle, UIScale);
        var right = MathF.Floor(Width / DevicePen.Cell) - 3;
        var top = List.GlobalPosition.Y - GlobalPosition.Y;
        var bottom = top + List.Height;
        pen.Rect(right, MathF.Floor(top / DevicePen.Cell), 1, MathF.Floor(List.Height / DevicePen.Cell), DevicePalettes.Phosphor);

        // Scrolled away: the line of the steps stays, the program is not there to be joined.
        var middle = program.GlobalPosition.Y - GlobalPosition.Y + program.Height / 2;
        if (middle < top || middle > bottom)
            return;

        pen.Rect(0, MathF.Floor(middle / DevicePen.Cell), right, 1, DevicePalettes.Phosphor);
    }
}
