// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using static Content.Client.Stylesheets.StylesheetHelpers;

namespace Content.Client.Stylesheets;

/// <summary>
///     Shells and parts of single machines: the fax, the jukebox, the fridge, the law rack.
/// </summary>
[DeviceSheetlet]
public sealed class EquipmentSheetlet : Sheetlet<DeviceStylesheet>
{
    public override StyleRule[] GetRules(DeviceStylesheet sheet, object config)
    {
        var rules = new List<StyleRule>();

        foreach (var (cls, texture) in new[]
                 {
                     (DeviceClass.Office, "body_office.png"),
                     (DeviceClass.Lacquer, "body_lacquer.png"),
                     (DeviceClass.Canvas, "body_canvas.png"),
                     (DeviceClass.Enamel, "body_enamel.png"),
                 })
        {
            rules.Add(E<Content.Client.UserInterface.Controls.FancyWindow>().Class(cls)
                .ParentOf(E<PanelContainer>().Class(StyleClass.BackgroundPanel))
                .Panel(DeviceSheetlet.Body(sheet, texture)));
        }

        var chrome = DeviceSheetlet.Box(sheet, "chrome.png", 10);

        var strip = DeviceSheetlet.Box(sheet, "title_strip.png", 10);
        strip.SetContentMarginOverride(StyleBox.Margin.Horizontal, 8);
        strip.SetContentMarginOverride(StyleBox.Margin.Vertical, 9);

        var tag = DeviceSheetlet.Box(sheet, "tag.png", 4);
        tag.Modulate = DevicePalettes.Paper;
        tag.SetContentMarginOverride(StyleBox.Margin.Horizontal, 4);
        tag.SetContentMarginOverride(StyleBox.Margin.Vertical, 2);

        var field = DeviceSheetlet.Box(sheet, "tag.png", 4);
        field.Modulate = DevicePalettes.Paper;
        field.SetContentMarginOverride(StyleBox.Margin.Horizontal, 8);
        field.SetContentMarginOverride(StyleBox.Margin.Vertical, 4);

        var makerPlate = DeviceSheetlet.Box(sheet, "maker_plate.png", 12);
        makerPlate.Mode = StyleBoxTexture.StretchMode.Tile;
        makerPlate.SetContentMarginOverride(StyleBox.Margin.Horizontal, 14);
        makerPlate.SetContentMarginOverride(StyleBox.Margin.Vertical, 8);

        rules.AddRange([
            E<PanelContainer>().Class(DeviceClass.Chrome).Panel(chrome),
            E<PanelContainer>().Class(DeviceClass.Tag).Panel(tag),
            E<LineEdit>().Class(DeviceClass.PaperField)
                .Prop(LineEdit.StylePropertyStyleBox, field)
                .Prop(LineEdit.StylePropertyCursorColor, DevicePalettes.InkRed)
                .Prop(LineEdit.StylePropertySelectionColor, DevicePalettes.Steel)
                .Prop("font-color", DevicePalettes.Ink),
            E<LineEdit>().Class(DeviceClass.PaperField).Pseudo(LineEdit.StylePseudoClassPlaceholder).Prop("font-color", DevicePalettes.InkDim),
            E<LineEdit>().Class(DeviceClass.PaperField).Class(LineEdit.StyleClassLineEditNotEditable).Prop("font-color", DevicePalettes.InkDim),
            E<PanelContainer>().Class(DeviceClass.MakerPlate).Panel(makerPlate),
            E<Label>().Class(DeviceClass.Engraving).Font(sheet.MarkingFont(12)).FontColor(DevicePalettes.DialInk),
            Key(DeviceClass.PullTab).Box(DeviceSheetlet.Key(sheet, "pull_tab.png", 18, 18, 6, 8, top: 2, bottom: 6, horizontal: 22)),
            Key(DeviceClass.PullTab).PseudoPressed().Box(DeviceSheetlet.Key(sheet, "pull_tab_pressed.png", 18, 18, 8, 6, top: 4, bottom: 4, horizontal: 22)),
            E<RichTextLabel>().Class(DeviceClass.Tag).Font(sheet.BaseFont.GetFont(9)),
            E<PanelContainer>().Class(DeviceClass.Grille).Panel(Tiled(sheet, "grille.png")),
            E<PanelContainer>().Class(DeviceClass.RackRail).Panel(Tiled(sheet, "rack_rail.png")),
            E<PanelContainer>().Class(DeviceClass.Board).Panel(Tiled(sheet, "board.png")),
            E<PanelContainer>().Class(DeviceClass.Contacts).Panel(Tiled(sheet, "contacts.png")),

            // Cards lie in the shade of the cabinet, the chosen one is under the lamp.
            Key(DeviceClass.TitleStrip).Box(strip),
            Key(DeviceClass.TitleStrip).PseudoPressed().Box(strip),
            Key(DeviceClass.TitleStrip).PseudoNormal().Prop(Control.StylePropertyModulateSelf, new Color(0.63f, 0.64f, 0.65f)),
            Key(DeviceClass.TitleStrip).PseudoHovered().Prop(Control.StylePropertyModulateSelf, new Color(0.76f, 0.77f, 0.78f)),
            Key(DeviceClass.TitleStrip).PseudoPressed().Prop(Control.StylePropertyModulateSelf, new Color(0.92f, 0.93f, 0.94f)),
            Key(DeviceClass.TitleStrip).PseudoDisabled().Prop(Control.StylePropertyModulateSelf, new Color(0.4f, 0.41f, 0.42f)),
            E<PanelContainer>().Class(DeviceClass.TitleStrip).Panel(strip).Prop(Control.StylePropertyModulateSelf, new Color(0.8f, 0.81f, 0.82f)),

            Key(DeviceClass.PaperRow).Box(PaperRow(0)),
            Key(DeviceClass.PaperRow).PseudoHovered().Box(PaperRow(0.18f)),
            Key(DeviceClass.PaperRow).PseudoPressed().Box(PaperRow(0.3f)),

            Key(DeviceClass.ShelfItem).Box(new StyleBoxFlat(Color.Transparent)),
            Key(DeviceClass.ShelfItem).PseudoHovered().Box(new StyleBoxFlat(DevicePalettes.Phosphor.WithAlpha(0.12f))),
            Key(DeviceClass.ShelfItem).PseudoPressed().Box(new StyleBoxFlat(DevicePalettes.Phosphor.WithAlpha(0.22f))),
        ]);

        foreach (var state in new[]
                 {
                     ContainerButton.StylePseudoClassNormal,
                     ContainerButton.StylePseudoClassHover,
                     ContainerButton.StylePseudoClassPressed,
                     ContainerButton.StylePseudoClassDisabled,
                 })
        {
            rules.Add(Key(DeviceClass.ShelfItem).Pseudo(state).Prop(Control.StylePropertyModulateSelf, Color.White));
        }

        return rules.ToArray();
    }

    private static MutableSelectorElement Key(string cls)
    {
        return E<ContainerButton>().Class(ContainerButton.StyleClassButton).Class(cls);
    }

    private static StyleBoxTexture Tiled(DeviceStylesheet sheet, string texture)
    {
        var box = DeviceSheetlet.Box(sheet, texture, 0);
        box.Mode = StyleBoxTexture.StretchMode.Tile;
        return box;
    }

    private static StyleBoxFlat PaperRow(float shade)
    {
        var row = new StyleBoxFlat(DevicePalettes.Ink.WithAlpha(shade)) { BorderColor = DevicePalettes.InkDim.WithAlpha(0.35f), BorderThickness = new Thickness(0, 0, 0, 1) };
        row.SetContentMarginOverride(StyleBox.Margin.Horizontal, 4);
        row.SetContentMarginOverride(StyleBox.Margin.Vertical, 3);
        return row;
    }
}
