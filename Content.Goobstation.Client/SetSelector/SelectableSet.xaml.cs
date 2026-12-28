// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client._BW.Device;
using Content.Goobstation.Shared.SetSelector;

namespace Content.Goobstation.Client.SetSelector;

[GenerateTypedNameReferences]
public sealed partial class SelectableSet : PanelContainer // BW: was a Control
{
    public SelectableSet(SelectableSetInfo set, SpriteSystem spriteSystem)
    {
        RobustXamlLoader.Load(this);

        Icon.Texture = spriteSystem.Frame0(set.Sprite);
        SetName.Text = Loc.GetString(set.Name);
        SetDescription.SetMessage(Loc.GetString(set.Description)); // BW: wraps
        SetButton.Text = Loc.GetString(set.Selected ? "bw-device-kit-taken" : "bw-device-kit-take"); // BW: without brackets, the lamp shows it
        // BW start: a latched key and a lamp instead of coloured buttons
        SetButton.Pressed = set.Selected;
        Lamp.State = set.Selected ? DeviceLampState.Green : DeviceLampState.Off;
        // BW end
    }
}
