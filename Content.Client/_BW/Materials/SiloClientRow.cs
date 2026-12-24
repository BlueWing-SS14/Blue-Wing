// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client._BW.Device;
using Content.Client._BW.Screen;
using Content.Client.Stylesheets;
using Content.Shared.Materials.OreSilo;
using Robust.Client.UserInterface.Controls;

namespace Content.Client._BW.Materials;

/// <summary>
///     A machine in the list of the material silo: whether it is connected, what it is and where it stands.
/// </summary>
public sealed class SiloClientRow : ContainerButton
{
    public const float StateWidth = 104;
    public const float PlaceWidth = 184;

    private readonly ScreenKey _state = new() { MouseFilter = MouseFilterMode.Ignore, MinWidth = StateWidth };
    private readonly Label _name = new() { StyleClasses = { DeviceClass.ReadoutGreen }, HorizontalExpand = true, ClipText = true };
    private readonly Label _place = new() { StyleClasses = { DeviceClass.Marking }, MinWidth = PlaceWidth, MaxWidth = PlaceWidth, ClipText = true };

    public SiloClientRow()
    {
        AddStyleClass(DeviceClass.Row);
        AddChild(new BoxContainer { SeparationOverride = 10, Children = { _state, _name, _place } });
    }

    public void Set(OreSiloClientEntry entry)
    {
        _state.Active = entry.Linked;
        _state.Danger = entry.Linked && !entry.InRange;
        _state.Text = Loc.GetString(!entry.Linked ? "bw-device-silo-free" : entry.InRange ? "bw-device-silo-linked" : "bw-device-silo-far");
        _name.Text = entry.Name;
        _place.Text = entry.Beacon;
        ToolTip = $"{entry.Name}, {entry.Beacon}";
    }
}
