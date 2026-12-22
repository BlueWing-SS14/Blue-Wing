// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.PDA;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using static Content.Client.Stylesheets.StylesheetHelpers;

namespace Content.Client.Stylesheets;

/// <summary>
///     The PDA as a worn handheld: a shell in the owner's job colour with trim strips, a black bezel and a screen.
///     The PDA tints the shell and the trim itself, so their textures are grey.
/// </summary>
[DeviceSheetlet]
public sealed class DevicePdaSheetlet : Sheetlet<DeviceStylesheet>
{
    public override StyleRule[] GetRules(DeviceStylesheet sheet, object config)
    {
        var shell = DeviceSheetlet.Box(sheet, "pda_case.png", 12);
        var trim = DeviceSheetlet.Box(sheet, "pda_band.png", 4);
        var bezel = DeviceSheetlet.Box(sheet, "bezel.png", 4);
        var screen = DeviceSheetlet.Screen(sheet);

        var footer = sheet.MarkingFont(12);

        return
        [
            E<PanelContainer>()
                .Class("PdaBackgroundRect")
                .Panel(shell)
                .Modulate(DeviceSheetlet.KeyTint(Color.FromHex("#444A4E"))),
            E<PanelContainer>().Class("PdaBackground").Panel(bezel).Modulate(Color.White),
            E<PdaWindow>()
                .ParentOf(E<PanelContainer>().Class("PdaBackground"))
                .Panel(trim),
            E<PanelContainer>().Class("PdaBorderRect").Panel(new StyleBoxEmpty()),
            E<PanelContainer>().Class("PdaContentBackground").Panel(screen).Modulate(Color.White),

            E<Label>().Class("PdaWindowFooterText").Font(footer).FontColor(Color.FromHex("#14161A")),
            E<Label>().Class("PdaContentFooterText").FontColor(DevicePalettes.PhosphorSoft),

            Settings(ContainerButton.StylePseudoClassNormal, "#101512", DevicePalettes.Phosphor),
            Settings(ContainerButton.StylePseudoClassHover, "#18211A", DevicePalettes.Phosphor),
            Settings(ContainerButton.StylePseudoClassPressed, "#1F2B21", DevicePalettes.Phosphor),
            Settings(ContainerButton.StylePseudoClassDisabled, "#101512", DevicePalettes.PhosphorDim),
            Program(ContainerButton.StylePseudoClassNormal, "#101512"),
            Program(ContainerButton.StylePseudoClassHover, "#1F2B21"),
            Program(ContainerButton.StylePseudoClassPressed, "#1F2B21"),
        ];
    }

    private static StyleRule Settings(string pseudo, string background, Color foreground)
    {
        return E<PdaSettingsButton>()
            .Pseudo(pseudo)
            .Prop(PdaSettingsButton.StylePropertyBgColor, Color.FromHex(background))
            .Prop(PdaSettingsButton.StylePropertyFgColor, foreground);
    }

    private static StyleRule Program(string pseudo, string background)
    {
        return E<PdaProgramItem>()
            .Pseudo(pseudo)
            .Prop(PdaProgramItem.StylePropertyBgColor, Color.FromHex(background));
    }
}
