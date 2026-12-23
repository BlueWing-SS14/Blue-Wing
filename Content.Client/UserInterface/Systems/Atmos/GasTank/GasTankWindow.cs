using Content.Client._BW.Device;
using Content.Client.Stylesheets;
using Content.Client.UserInterface.Controls;
using Content.Shared.Atmos.Components;
using Content.Shared.Atmos.EntitySystems;
using Content.Shared.Timing.Systems;
using Robust.Client.UserInterface.Controls;
using Robust.Shared.Timing;
using static Robust.Client.UserInterface.Controls.BoxContainer;

namespace Content.Client.UserInterface.Systems.Atmos.GasTank;

// BW: rebuilt as a regulator screwed onto the tank, with a dial and drums
public sealed partial class GasTankWindow : FancyWindow
{
    [Dependency] private IEntityManager _entManager = default!;

    private readonly DeviceDial _pressureDial;
    private readonly DeviceDrum _pressureDrum;
    private readonly DeviceDrum _outputDrum;
    private readonly DeviceSign _internalsLamp;
    private readonly Button _btnInternals;

    public EntityUid Entity;

    public event Action<float>? OnOutputPressure;
    public event Action? OnToggleInternals;

    public GasTankWindow()
    {
        IoCManager.InjectDependencies(this);

        AddStyleClass(DeviceClass.Handheld);
        Resizable = false;

        _pressureDial = new DeviceDial
        {
            MaxValue = 3000,
            DangerFrom = 2400,
            Unit = Loc.GetString("bw-device-unit-pressure"),
            HorizontalAlignment = HAlignment.Center,
        };
        _pressureDrum = new DeviceDrum { Digits = 5, Decimals = 1 };
        _outputDrum = new DeviceDrum { Digits = 4, Decimals = 1, Editable = true };
        _internalsLamp = new DeviceSign { Text = Loc.GetString("bw-device-mask"), HorizontalAlignment = HAlignment.Center };
        _btnInternals = new Button { Text = Loc.GetString("bw-device-mask-connect"), HorizontalExpand = true };

        ContentsContainer.AddChild(new BoxContainer
        {
            Orientation = LayoutOrientation.Vertical,
            Children =
            {
                new PanelContainer { StyleClasses = { DeviceClass.Band, DeviceClass.BandAtmos } },
                new BoxContainer
                {
                    Orientation = LayoutOrientation.Vertical,
                    SeparationOverride = 6,
                    Margin = new Thickness(14, 12, 14, 14),
                    Children =
                    {
                        Marking("bw-device-tank-pressure"),
                        _pressureDial,
                        _pressureDrum,
                        Marking("gas-tank-window-output-pressure-label"),
                        _outputDrum,
                        new PanelContainer
                        {
                            StyleClasses = { DeviceClass.Plate },
                            Children =
                            {
                                new BoxContainer
                                {
                                    Orientation = LayoutOrientation.Vertical,
                                    SeparationOverride = 6,
                                    Children = { _internalsLamp, _btnInternals },
                                },
                            },
                        },
                    },
                },
            },
        });

        _outputDrum.OnCommitted += pressure => OnOutputPressure?.Invoke(pressure);
        _btnInternals.OnPressed += _ => OnToggleInternals?.Invoke();
    }

    private static Label Marking(string text)
    {
        return new Label
        {
            Text = Loc.GetString(text),
            StyleClasses = { DeviceClass.Marking },
            HorizontalAlignment = HAlignment.Center,
        };
    }

    public void SetTitle(string name)
    {
        Title = name;
    }

    public void UpdateState(GasTankBoundUserInterfaceState state)
    {
        _pressureDial.Value = _pressureDrum.Value = state.TankPressure;
    }

    public void Update(bool canConnectInternals, bool internalsConnected, float outputPressure)
    {
        _btnInternals.Disabled = !canConnectInternals;
        _btnInternals.Text = Loc.GetString(internalsConnected ? "bw-device-mask-disconnect" : "bw-device-mask-connect");
        _internalsLamp.State = internalsConnected ? DeviceLampState.Green : DeviceLampState.Off;
        // Someone who is typing is not disturbed, the drums take care of that.
        _outputDrum.Value = outputPressure;
        if (_entManager.TryGetComponent(Entity, out GasTankComponent? tank))
            _outputDrum.MaxValue = tank.MaxReleasePressure;
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        // Easier than managing state on any ent changes. Previously this was just ticked on server's GasTankSystem.
        if (_entManager.TryGetComponent(Entity, out GasTankComponent? tank))
        {
            var canConnectInternals = _entManager.System<SharedGasTankSystem>().CanConnectToInternals((Entity, tank));
            _btnInternals.Disabled = !canConnectInternals;
        }

        if (!_btnInternals.Disabled)
        {
            _btnInternals.Disabled = _entManager.System<UseDelaySystem>().IsDelayed(Entity, id: SharedGasTankSystem.GasTankDelay);
        }
    }
}
