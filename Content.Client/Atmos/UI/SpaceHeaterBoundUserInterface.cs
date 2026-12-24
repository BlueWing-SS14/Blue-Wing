using Content.Client._BW.Device; // BW
using Content.Shared.Atmos.Piping.Portable.Components;
using JetBrains.Annotations;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;

namespace Content.Client.Atmos.UI;

/// <summary>
///     Initializes a <see cref="SpaceHeaterWindow"/> and updates it when new server messages are received.
/// </summary>
[UsedImplicitly]
public sealed class SpaceHeaterBoundUserInterface : BoundUserInterface
{
    [ViewVariables]
    private SpaceHeaterWindow? _window;

    public SpaceHeaterBoundUserInterface(EntityUid owner, Enum uiKey) : base(owner, uiKey)
    {
    }

    protected override void Open()
    {
        base.Open();

        _window = this.CreateWindow<SpaceHeaterWindow>();

        _window.ToggleStatusButton.OnToggled += _ => OnToggleStatusButtonPressed();
        // BW start
        _window.OnMode += mode => SendMessage(new SpaceHeaterChangeModeMessage(mode));
        _window.OnPowerLevel += level => SendMessage(new SpaceHeaterChangePowerLevelMessage(level));
        _window.OnTemperature += OnTemperatureRangeChanged;
        _window.SetPlate(MakerPlate.Serial(EntMan, Owner));
        // BW end
    }

    private void OnToggleStatusButtonPressed()
    {
        SendMessage(new SpaceHeaterToggleMessage());
    }

    private void OnTemperatureRangeChanged(float changeAmount)
    {
        SendMessage(new SpaceHeaterChangeTemperatureMessage(changeAmount));
    }

    /// <summary>
    ///     Update the UI state based on server-sent info
    /// </summary>
    /// <param name="state"></param>
    protected override void UpdateState(BoundUserInterfaceState state)
    {
        base.UpdateState(state);
        if (_window == null || state is not SpaceHeaterBoundUserInterfaceState cast)
            return;

        _window.SetActive(cast.Enabled);
        _window.SetKeys(cast.Mode, cast.PowerLevel); // BW

        _window.MinTemp = cast.MinTemperature;
        _window.MaxTemp = cast.MaxTemperature;
        _window.SetTemperature(cast.TargetTemperature);
    }

    protected override void Dispose(bool disposing)
    {
        base.Dispose(disposing);
        if (!disposing)
            return;
        _window?.Dispose();
    }
}
