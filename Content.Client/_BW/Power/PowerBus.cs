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
    private const float BatteryY = 75;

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
    private readonly IResourceCache _cache;
    private readonly Font _font;

    private readonly List<(Control Control, Vector2 Place, float Fixture)> _places = new();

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
        _cache = IoCManager.Resolve<IResourceCache>();
        _font = _cache.GetFont(["/Fonts/_BW/PixellariCyrillic/Pixellari.ttf"], 12);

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
        Put(through, 220, 2, 80);
        Put(_through, 253, 22, 47);

        Put(InputKnife, 124, 0);
        Put(OutputKnife, 372, 0);

        var battery = Marking();
        battery.Text = Loc.GetString("bw-device-bus-battery");
        battery.Align = Label.AlignMode.Right;
        battery.SetWidth = 130;
        Put(battery, 138, 112, 130);
        Put(_battery, 354, 108);

        var level = Marking();
        level.Text = Loc.GetString("bw-device-bus-charge");
        level.Align = Label.AlignMode.Center;
        level.SetWidth = 76;
        Put(level, 111, 140, 76);
        Put(_level, 115, 156, 72);
        Put(_charge = new DeviceLampRow(), 200, 160);
    }

    private static Label Marking()
    {
        return new Label { StyleClasses = { DeviceClass.Marking } };
    }

    /// <param name="fixture">The point of the control that keeps to the drawing, from its left side.</param>
    private void Put(Control control, float x, float y, float fixture = 0)
    {
        AddChild(control);
        _places.Add((control, new Vector2(x, y), fixture));
    }

    /// <summary>
    ///     The drawing is made of whole squares and may be larger than the scale asks, everything on it moves apart then.
    /// </summary>
    private void Place()
    {
        var square = DevicePen.Fit(1, 1, UIScale) / DevicePen.Cell;
        SetSize = new Vector2(600, 210) * square;
        foreach (var (control, place, fixture) in _places)
        {
            SetPosition(control, new Vector2((place.X + fixture) * square.X - fixture, place.Y * square.Y));
        }
    }

    protected override void EnteredTree()
    {
        base.EnteredTree();
        Place();
    }

    protected override void UIScaleChanged()
    {
        base.UIScaleChanged();
        Place();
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

        var pen = DevicePen.Whole(handle, UIScale);
        foreach (var x in new[] { 40, 130, 164, 264 })
        {
            pen.Texture(Get("insulator"), x, BusY + 3);
        }

        Bus(pen, 7, 57, _inputLive);
        Bus(pen, 116, 72, _middleLive);
        Bus(pen, 240, 50, _outputLive);
        pen.Texture(Get(_inputLive ? "lug_live" : "lug_dead"), 2, BusY - 8);
        pen.Texture(Get(_outputLive ? "lug_live" : "lug_dead"), 284, BusY - 8);
        foreach (var x in new[] { 30, 134, 164, 262 })
        {
            // The way of the current, stamped on the bus.
            pen.Arrow(x, BusY, Direction.East, DevicePalettes.Outline.WithAlpha(0.6f));
        }

        // The branch down to the battery, behind the pointer.
        pen.Stretch(Get(_middleLive ? "busbar_up_live" : "busbar_up_dead"), BranchX - 4, BusY + 3, 8, BatteryY - BusY - 3);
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

    private Texture Get(string name)
    {
        return _cache.GetTexture(DeviceStylesheet.DeviceRoot / $"{name}.png");
    }

    private void Bus(DevicePen pen, float x, float length, bool live)
    {
        pen.Stretch(Get(live ? "busbar_live" : "busbar_dead"), x, BusY - 4, length, 8);
    }

    /// <summary>A round pointer: down when the battery charges, up when it feeds the output, across when it rests.</summary>
    private void Pointer(DevicePen pen, float x, float y)
    {
        pen.Texture(Get("flow_dial"), x - 12, y - 12);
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
