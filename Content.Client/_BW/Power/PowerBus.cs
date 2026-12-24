// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Numerics;
using Content.Client._BW.Device;
using Content.Client.Resources;
using Content.Client.Stylesheets;
using Content.Shared.Power;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Power;

/// <summary>
///     The inside of a distribution board: a copper bus from the input to the output, a knife switch on either side, and
///     a branch to the battery with a pointer that turns to where the energy goes.
/// </summary>
public sealed class PowerBus : LayoutContainer
{
    private const float BusY = 38;
    private const float BranchX = 150;
    private const float BatteryY = 73;

    private readonly Label _inputLabel;
    private readonly Label _outputLabel;
    private readonly DeviceSign _inputLamp;
    private readonly DeviceSign _outputLamp;
    private readonly DeviceDrum _input = Drum();
    private readonly DeviceDrum _output = Drum();
    private readonly DeviceDrum _through = Drum();
    private readonly DeviceDrum _battery = Drum();
    private readonly DeviceDrum _level = new() { Digits = 3 };
    private readonly DeviceLampRow _charge;
    private readonly Font _font;

    private bool _inputLive;
    private bool _middleLive;
    private bool _outputLive;
    private int _flow;

    public readonly BusKnife InputKnife = new();
    public readonly BusKnife OutputKnife = new();

    private static DeviceDrum Drum()
    {
        return new DeviceDrum { Digits = 3, Decimals = 1 };
    }

    public PowerBus()
    {
        SetSize = new Vector2(600, 206);
        _font = IoCManager.Resolve<IResourceCache>().GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);

        Put(_inputLabel = Marking(), 14, 38);
        Put(_outputLabel = Marking(), 490, 38);
        Put(_inputLamp = new DeviceSign { Text = Loc.GetString("bw-device-line-live") }, 14, 106);
        Put(_outputLamp = new DeviceSign { Text = Loc.GetString("bw-device-line-live") }, 490, 106);
        Put(_input, 14, 130);
        Put(_output, 490, 130);

        var through = Marking();
        through.Text = Loc.GetString("bw-device-bus-through");
        through.Align = Label.AlignMode.Center;
        through.SetWidth = 160;
        Put(through, 220, 2);
        Put(_through, 253, 22);

        Put(InputKnife, 124, (int) ((BusY - BusKnife.BusY) * DevicePen.Cell));
        Put(OutputKnife, 372, (int) ((BusY - BusKnife.BusY) * DevicePen.Cell));

        var battery = Marking();
        battery.Text = Loc.GetString("bw-device-bus-battery");
        battery.Align = Label.AlignMode.Right;
        battery.SetWidth = 130;
        Put(battery, 142, 112);
        Put(_battery, 354, 100);

        var level = Marking();
        level.Text = Loc.GetString("bw-device-bus-charge");
        level.Align = Label.AlignMode.Center;
        level.SetWidth = 76;
        Put(level, 111, 136);
        Put(_level, 115, 152);
        Put(_charge = new DeviceLampRow(), 200, 156);
    }

    private static Label Marking()
    {
        return new Label { StyleClasses = { DeviceClass.Marking } };
    }

    private void Put(Control control, int x, int y)
    {
        AddChild(control);
        SetPosition(control, new Vector2(x, y));
    }

    /// <param name="delta">How much goes into the battery, less than zero when it comes out.</param>
    public void Update(BatteryBuiState state, float delta)
    {
        _inputLabel.Text = Loc.GetString("bw-device-bus-input", ("voltage", BatteryPanels.VoltageName(state.InputVoltage)));
        _outputLabel.Text = Loc.GetString("bw-device-bus-output", ("voltage", BatteryPanels.VoltageName(state.OutputVoltage)));
        _inputLamp.State = state.SupplyingNetworkHasPower ? DeviceLampState.Green : DeviceLampState.Off;
        _outputLamp.State = state.LoadingNetworkHasPower ? DeviceLampState.Green : DeviceLampState.Off;

        _input.Value = state.CurrentReceiving / 1000;
        _output.Value = state.CurrentSupply / 1000;
        _through.Value = Math.Min(state.CurrentReceiving, state.CurrentSupply) / 1000;
        _battery.Value = MathF.Abs(delta) / 1000;
        _level.Value = MathF.Floor(state.Charge / state.Capacity * 100 + 0.001f);
        _charge.SetLevel(state.Charge / state.Capacity, BatteryPanels.ChargeLamp(state));

        InputKnife.Pressed = state.CanCharge;
        OutputKnife.Pressed = state.CanDischarge;

        _inputLive = state.SupplyingNetworkHasPower;
        _middleLive = _inputLive && state.CanCharge || state.Charge > 0;
        _outputLive = state.LoadingNetworkHasPower || _middleLive && state.CanDischarge;
        InputKnife.Live = _inputLive;
        OutputKnife.Live = _middleLive;
        _flow = Math.Sign(delta);
    }

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);

        var pen = new DevicePen(handle, UIScale);
        foreach (var x in new[] { 53, 126, 170, 247 })
        {
            Insulator(pen, x);
        }

        Bus(pen, 7, 62, _inputLive);
        Bus(pen, 114, 72, _middleLive);
        Bus(pen, 238, 55, _outputLive);
        Terminal(pen, 3, _inputLive);
        Terminal(pen, 286, _outputLive);
        Arrow(pen, 34);
        Arrow(pen, 134);
        Arrow(pen, 162);
        Arrow(pen, 262);

        // The branch down to the battery, behind the pointer.
        var (copper, light) = Paint(_middleLive);
        pen.Rect(BranchX - 4, BusY + 5, 8, BatteryY - BusY - 5, DevicePalettes.Outline);
        pen.Rect(BranchX - 3, BusY + 4, 6, BatteryY - BusY - 4, copper);
        pen.Rect(BranchX - 3, BusY + 4, 1, BatteryY - BusY - 4, light);
        pen.Part(94, BatteryY, 112, 20, DevicePalettes.Bakelite, DevicePalettes.SteelDark);

        // The scale of the lamps, engraved under them.
        for (var i = 0; i <= 10; i++)
        {
            pen.Rect(MathF.Min(100 + i * 10, 199), BatteryY + 21, 1, i % 5 == 0 ? 3 : 1, DevicePalettes.TextDim);
        }

        pen.Text(_font, "0", 100, BatteryY + 28, DevicePalettes.ShellInk);
        pen.Text(_font, "50", 150, BatteryY + 28, DevicePalettes.ShellInk);
        pen.Text(_font, "100 %", 199, BatteryY + 28, DevicePalettes.ShellInk);

        Pointer(pen, BranchX, 57);
    }

    private static (Color Copper, Color Light) Paint(bool live)
    {
        return live
            ? (DevicePalettes.Copper, DevicePalettes.CopperLight)
            : (DevicePalettes.CopperDark, DevicePalettes.Copper);
    }

    private static void Bus(DevicePen pen, float x, float length, bool live)
    {
        var (copper, light) = Paint(live);
        pen.Rect(x, BusY - 5, length, 10, DevicePalettes.Outline);
        pen.Rect(x, BusY - 4, length, 8, copper);
        pen.Rect(x, BusY - 4, length, 2, light);
    }

    private static void Terminal(DevicePen pen, float x, bool live)
    {
        var (copper, light) = Paint(live);
        pen.Part(x, BusY - 8, 11, 16, copper, light);
        pen.Rect(x + 3, BusY - 3, 5, 5, DevicePalettes.Outline);
        pen.Rect(x + 4, BusY - 2, 3, 3, DevicePalettes.Steel);
    }

    /// <summary>A ceramic post that holds the bus off the panel.</summary>
    private static void Insulator(DevicePen pen, float x)
    {
        for (var i = 0; i < 3; i++)
        {
            pen.Rect(x - 5, BusY + 4 + i * 3, 11, 2, DevicePalettes.Paper);
            pen.Rect(x - 5, BusY + 5 + i * 3, 11, 1, DevicePalettes.Steel);
            pen.Rect(x - 3, BusY + 6 + i * 3, 7, 1, DevicePalettes.SteelDark);
        }
    }

    /// <summary>The way of the current, painted on the bus.</summary>
    private static void Arrow(DevicePen pen, float x)
    {
        for (var i = 0; i < 3; i++)
        {
            pen.Rect(x + i, BusY - 3 + i, 2, 6 - i * 2, DevicePalettes.Outline);
        }
    }

    /// <summary>A round pointer: down when the battery charges, up when it feeds the output, across when it rests.</summary>
    private void Pointer(DevicePen pen, float x, float y)
    {
        for (var row = -8; row <= 8; row++)
        {
            var half = MathF.Round(MathF.Sqrt(8.5f * 8.5f - row * row));
            pen.Rect(x - half, y + row, half * 2, 1, DevicePalettes.Outline);
            pen.Rect(x - half + 1, y + row, half * 2 - 2, 1, MathF.Abs(row) == 8 ? DevicePalettes.Outline : DevicePalettes.SteelDark);
        }

        if (_flow == 0)
        {
            pen.Rect(x - 5, y - 1, 10, 2, DevicePalettes.TextDim);
            return;
        }

        var color = _flow > 0 ? DevicePalettes.Phosphor : DevicePalettes.CopperLight;
        pen.Rect(x - 1, y - 5, 2, 11, color);
        for (var i = 0; i < 4; i++)
        {
            pen.Rect(x - 1 - i, y + (_flow > 0 ? 5 - i : -5 + i), 2 + i * 2, 1, color);
        }
    }
}
