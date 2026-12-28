// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Screen;

/// <summary>
///     A line of a readiness list. Only the check that is in the way now stands out, the ones after it wait their turn.
/// </summary>
public sealed class ScreenCheck : BoxContainer
{
    public enum CheckState : byte
    {
        Done,
        Failed,
        Waiting,
    }

    private readonly Mark _mark = new();
    private readonly Label _name = new() { StyleClasses = { DeviceClass.ReadoutGreen }, HorizontalExpand = true, ClipText = true };
    private readonly Label _state = new() { StyleClasses = { DeviceClass.ReadoutGreen } };

    public string? Text
    {
        get => _name.Text;
        set => _name.Text = value;
    }

    public ScreenCheck()
    {
        SeparationOverride = 8;
        AddChild(_mark);
        AddChild(_name);
        AddChild(_state);
        Set(CheckState.Waiting);
    }

    public void Set(CheckState state)
    {
        var color = state switch
        {
            CheckState.Done => DevicePalettes.Phosphor,
            CheckState.Failed => DevicePalettes.Rust,
            _ => DevicePalettes.PhosphorSoft,
        };
        _mark.State = state;
        _name.FontColorOverride = _state.FontColorOverride = color;
        _state.Text = Loc.GetString($"bw-device-check-{state}");
    }

    private sealed class Mark : Control
    {
        public CheckState State;

        public Mark()
        {
            SetSize = new System.Numerics.Vector2(16, 16);
            VerticalAlignment = VAlignment.Center;
        }

        protected override void Draw(DrawingHandleScreen handle)
        {
            base.Draw(handle);

            var pen = new DevicePen(handle, UIScale);
            switch (State)
            {
                case CheckState.Done:
                    pen.Rect(0, 4, 2, 2, DevicePalettes.Phosphor);
                    pen.Rect(1, 5, 2, 2, DevicePalettes.Phosphor);
                    for (var i = 0; i < 5; i++)
                    {
                        pen.Rect(3 + i, 5 - i, 1, 2, DevicePalettes.Phosphor);
                    }

                    break;
                case CheckState.Failed:
                    pen.Rect(0, 0, 8, 8, DevicePalettes.Rust);
                    pen.Rect(3, 1, 2, 4, DevicePalettes.Screen);
                    pen.Rect(3, 6, 2, 1, DevicePalettes.Screen);
                    break;
                default:
                    pen.Rect(3, 3, 2, 2, DevicePalettes.PhosphorSoft);
                    break;
            }
        }
    }
}
