// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.ContextMenu.UI;
using Content.Client.MainMenu.UI;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using static Content.Client.Stylesheets.StylesheetHelpers;

namespace Content.Client.Stylesheets;

/// <summary>
///     Popup menus and the main menu. A context menu is a strip of dark plate where the hovered line goes rust red,
///     like a selection on the lists.
/// </summary>
[DeviceSheetlet]
public sealed class DeviceMenuSheetlet : Sheetlet<DeviceStylesheet>
{
    public override StyleRule[] GetRules(DeviceStylesheet sheet, object config)
    {
        var popup = DeviceSheetlet.Box(sheet, "tooltip.png", 4);
        popup.SetContentMarginOverride(StyleBox.Margin.All, ContextMenuElement.ElementMargin);

        // Main menu keys are the big ones: this is the first thing a player presses.
        var key = DeviceSheetlet.Key(sheet, "key.png", 6, 6, 6, 8, top: 4, bottom: 8, horizontal: 16);
        var keyPressed = DeviceSheetlet.Key(sheet, "key_pressed.png", 6, 6, 8, 6,
            top: 4 + DeviceSheetlet.KeyTravel, bottom: 8 - DeviceSheetlet.KeyTravel, horizontal: 16);

        return
        [
            E<PanelContainer>().Class(ContextMenuPopup.StyleClassContextMenuPopup).Panel(popup),
            Item(ContainerButton.StylePseudoClassNormal, Color.Transparent),
            Item(ContainerButton.StylePseudoClassHover, DevicePalettes.Selection),
            Item(ContainerButton.StylePseudoClassPressed, Color.FromHex("#54211F")),
            Item(ContainerButton.StylePseudoClassDisabled, Color.Transparent),

            E<Button>()
                .Identifier(MainMenuControl.StyleIdentifierMainMenu)
                .ParentOf(E<Label>())
                .Font(sheet.MarkingFont(12)),
            E<Button>().Identifier(MainMenuControl.StyleIdentifierMainMenu).Box(key),
            E<Button>().Identifier(MainMenuControl.StyleIdentifierMainMenu).PseudoPressed().Box(keyPressed),
            // Character editor: a locked value lights its padlock.
            E<TextureButton>().Identifier("RandomizerLockButton").Modulate(DevicePalettes.TextDim),
            E<TextureButton>().Identifier("RandomizerLockButton").PseudoHovered().Modulate(DevicePalettes.Text),
            E<TextureButton>().Identifier("RandomizerLockButton").PseudoPressed().Modulate(DevicePalettes.Amber),
            E<BoxContainer>()
                .Identifier(MainMenuControl.StyleIdentifierMainMenuVBox)
                .Prop(BoxContainer.StylePropertySeparation, 4),
        ];
    }

    private static StyleRule Item(string pseudo, Color color)
    {
        return E<ContextMenuElement>()
            .Class(ContextMenuElement.StyleClassContextMenuButton)
            .Pseudo(pseudo)
            .Modulate(color);
    }
}
