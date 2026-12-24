// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.UserInterface.Controls;
using Content.Client.UserInterface.Systems.Chat.Controls;
using Content.Client.UserInterface.Systems.Chat.Widgets;
using Content.Goobstation.UIKit.UserInterface.Controls;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using static Content.Client.Stylesheets.StylesheetHelpers;

namespace Content.Client.Stylesheets;

/// <summary>
///     Controls of a console screen. Keys are outlined text blocks that light up, the selected thing is shown in
///     inverse video, inputs are underlined fields.
/// </summary>
[TerminalSheetlet]
public sealed class TerminalSheetlet : Sheetlet<TerminalStylesheet>
{
    private static readonly string?[] KeyClasses =
    [
        null,
        StyleClass.ButtonOpenLeft,
        StyleClass.ButtonOpenRight,
        StyleClass.ButtonOpenBoth,
        StyleClass.ButtonSquare,
        StyleClass.ButtonSmall,
        StyleClass.ButtonBig,
    ];

    public override StyleRule[] GetRules(TerminalStylesheet sheet, object config)
    {
        var rules = new List<StyleRule>();
        AddWindowRules(rules, sheet);
        AddKeyRules(rules);
        AddInputRules(rules, sheet);
        AddTextRules(rules, sheet);
        AddPartRules(rules);
        AddChatRules(rules, sheet);
        return rules.ToArray();
    }

    private static void AddWindowRules(List<StyleRule> rules, TerminalStylesheet sheet)
    {
        // The case and the glass are one texture, TerminalGlass draws scanlines over it.
        var monitor = DeviceSheetlet.Box(sheet, "monitor.png", 16);

        rules.AddRange([
            E<FancyWindow>()
                .ParentOf(E<PanelContainer>().Class(StyleClass.BackgroundPanel))
                .Panel(monitor)
                .Modulate(Color.White),
            E<Label>().Class("FancyWindowTitle").Margin(new Thickness(6, 0, 0, 0)),
            // Keeps the contents on the glass.
            E().Class("WindowContentsContainer").Margin(new Thickness(16, 8, 16, 16)),
        ]);
    }

    private static void AddKeyRules(List<StyleRule> rules)
    {
        foreach (var cls in KeyClasses)
        {
            var small = cls == StyleClass.ButtonSmall;
            AddKey(rules, cls, null, small, TerminalPalette.Line, TerminalPalette.Dim, TerminalPalette.Text);
        }

        var idle = new StyleBoxEmpty();
        rules.AddRange([
            Key().Class(TerminalClass.ListKey).Box(idle),
            Key().Class(TerminalClass.ListKey).PseudoNormal().Box(idle).Modulate(Color.White),
            Key().Class(TerminalClass.ListKey).PseudoHovered().Box(Flat(TerminalPalette.GlassHover, 0, 0)).Modulate(Color.White),
            Key().Class(TerminalClass.ListKey).PseudoPressed().Box(Flat(TerminalPalette.Line, 0, 0)).Modulate(Color.White),
            Key().Class(TerminalClass.ListKey).PseudoDisabled().Box(idle).Modulate(Color.White),
        ]);

        var chosen = Outline(TerminalPalette.Line, TerminalPalette.Text, 10, 4);
        rules.AddRange([
            Key().Class(TerminalClass.Selected).PseudoNormal().Box(chosen).Modulate(Color.White),
            Key().Class(TerminalClass.Selected).PseudoHovered().Box(chosen).Modulate(Color.White),
            Key().Class(TerminalClass.Selected).PseudoDisabled().Box(chosen).Modulate(Color.White),
        ]);

        // Lighting up must not resize a small key.
        var chosenSmall = Outline(TerminalPalette.Line, TerminalPalette.Text, 5, 1);
        rules.AddRange([
            Key().Class(TerminalClass.Selected).Class(StyleClass.ButtonSmall).PseudoNormal().Box(chosenSmall).Modulate(Color.White),
            Key().Class(TerminalClass.Selected).Class(StyleClass.ButtonSmall).PseudoHovered().Box(chosenSmall).Modulate(Color.White),
            Key().Class(TerminalClass.Selected).Class(StyleClass.ButtonSmall).PseudoDisabled().Box(chosenSmall).Modulate(Color.White),
        ]);

        AddKey(rules, StyleClass.Positive, null, false, TerminalPalette.Dim, TerminalPalette.Text, TerminalPalette.Bright);
        AddKey(rules, StyleClass.Negative, TerminalPalette.Red, false, Color.FromHex("#6E3A33"), TerminalPalette.Red, TerminalPalette.Red);

        rules.AddRange([
            Key().PseudoHovered().ParentOf(E<Label>()).FontColor(TerminalPalette.Bright),
            Key().PseudoPressed().ParentOf(E<Label>()).FontColor(TerminalPalette.Glass),
            Key().PseudoDisabled().ParentOf(E<Label>()).FontColor(TerminalPalette.Faint),
            Key().PseudoPressed().ParentOf(E<BoxContainer>()).ParentOf(E<Label>()).FontColor(TerminalPalette.Glass),
            Key().PseudoDisabled().ParentOf(E<BoxContainer>()).ParentOf(E<Label>()).FontColor(TerminalPalette.Faint),
        ]);

        rules.Add(E<TabContainer>()
            .Prop(TabContainer.StylePropertyPanelStyleBox, Outline(Color.Transparent, TerminalPalette.Line, 8, 8))
            .Prop(TabContainer.StylePropertyTabStyleBox, Outline(TerminalPalette.Text, TerminalPalette.Text, 10, 2))
            .Prop(TabContainer.StylePropertyTabStyleBoxInactive, Outline(TerminalPalette.Glass, TerminalPalette.Line, 10, 2))
            .Prop(TabContainer.stylePropertyTabFontColor, TerminalPalette.Glass)
            .Prop(TabContainer.StylePropertyTabFontColorInactive, TerminalPalette.Dim));
    }

    /// <param name="text">Label colour, null leaves the usual one.</param>
    private static void AddKey(List<StyleRule> rules, string? cls, Color? text, bool small, Color line, Color hoverLine, Color lit)
    {
        var x = small ? 5 : 10;
        var y = small ? 1 : 4;
        var normal = Outline(TerminalPalette.Glass, line, x, y);
        var hovered = Outline(TerminalPalette.GlassHover, hoverLine, x, y);
        var pressed = Outline(lit, lit, x, y);
        var disabled = Outline(Color.Transparent, TerminalPalette.GlassHover, x, y);

        rules.AddRange([
            Key().MaybeClass(cls).Box(normal),
            Key().MaybeClass(cls).PseudoNormal().Box(normal).Modulate(Color.White),
            Key().MaybeClass(cls).PseudoHovered().Box(hovered).Modulate(Color.White),
            Key().MaybeClass(cls).PseudoPressed().Box(pressed).Modulate(Color.White),
            Key().MaybeClass(cls).PseudoDisabled().Box(disabled).Modulate(Color.White),
        ]);

        if (text is not { } color)
            return;

        rules.AddRange([
            Key().MaybeClass(cls).PseudoNormal().ParentOf(E<Label>()).FontColor(color),
            Key().MaybeClass(cls).PseudoHovered().ParentOf(E<Label>()).FontColor(color),
        ]);
    }

    private static void AddInputRules(List<StyleRule> rules, TerminalStylesheet sheet)
    {
        var field = new StyleBoxFlat(TerminalPalette.GlassField)
        {
            BorderColor = TerminalPalette.Dim,
            BorderThickness = new Thickness(0, 0, 0, 1),
        };
        field.SetContentMarginOverride(StyleBox.Margin.Horizontal, 6);
        field.SetContentMarginOverride(StyleBox.Margin.Vertical, 4);

        var bar = Outline(TerminalPalette.Glass, TerminalPalette.Line, 0, 9);
        var barFill = new StyleBoxFlat(TerminalPalette.Dim) { BorderColor = Color.Transparent, BorderThickness = new Thickness(3) };
        barFill.SetContentMarginOverride(StyleBox.Margin.Vertical, 9);

        rules.AddRange([
            E<LineEdit>()
                .Prop(LineEdit.StylePropertyStyleBox, field)
                .Prop(LineEdit.StylePropertyCursorColor, TerminalPalette.Bright)
                .Prop(LineEdit.StylePropertySelectionColor, TerminalPalette.Line),
            E<PanelContainer>().Class(TerminalClass.Input).Panel(field),
            E<PanelContainer>().Class(OptionButton.StyleClassOptionsBackground).Panel(Outline(TerminalPalette.Glass, TerminalPalette.Dim, 0, 0)),
            E<TextEdit>()
                .Prop(TextEdit.StylePropertyCursorColor, TerminalPalette.Bright)
                .Prop(TextEdit.StylePropertySelectionColor, TerminalPalette.Line),

            E<ItemList>()
                .Prop("font-color", TerminalPalette.Text)
                .Prop(ItemList.StylePropertyBackground, new StyleBoxEmpty())
                .Prop(ItemList.StylePropertyItemBackground, Flat(Color.Transparent, 6, 3))
                .Prop(ItemList.StylePropertyDisabledItemBackground, Flat(Color.Transparent, 6, 3))
                .Prop(ItemList.StylePropertySelectedItemBackground, Flat(TerminalPalette.Line, 6, 3)),

            E<ProgressBar>()
                .Prop(ProgressBar.StylePropertyBackground, bar)
                .Prop(ProgressBar.StylePropertyForeground, barFill),

            E<TextureRect>()
                .Class(CheckBox.StyleClassCheckBox)
                .Prop(TextureRect.StylePropertyTexture, sheet.DeviceTexture("check_off.png")),
            E<TextureRect>()
                .Class(CheckBox.StyleClassCheckBox)
                .Class(CheckBox.StyleClassCheckBoxChecked)
                .Prop(TextureRect.StylePropertyTexture, sheet.DeviceTexture("check_on.png")),
            E<TextureRect>()
                .Class(OptionButton.StyleClassOptionTriangle)
                .Modulate(TerminalPalette.Text),

            E<VScrollBar>().Prop(ScrollBar.StylePropertyGrabber, Grabber(TerminalPalette.Line, true)),
            E<VScrollBar>().PseudoHovered().Prop(ScrollBar.StylePropertyGrabber, Grabber(TerminalPalette.Dim, true)),
            E<VScrollBar>().PseudoPressed().Prop(ScrollBar.StylePropertyGrabber, Grabber(TerminalPalette.Text, true)),
            E<HScrollBar>().Prop(ScrollBar.StylePropertyGrabber, Grabber(TerminalPalette.Line, false)),
            E<HScrollBar>().PseudoHovered().Prop(ScrollBar.StylePropertyGrabber, Grabber(TerminalPalette.Dim, false)),
            E<HScrollBar>().PseudoPressed().Prop(ScrollBar.StylePropertyGrabber, Grabber(TerminalPalette.Text, false)),
        ]);
    }

    private static void AddTextRules(List<StyleRule> rules, TerminalStylesheet sheet)
    {
        var font = sheet.GetTerminalFont(12);

        rules.AddRange([
            E().Prop("font", font),
            E<Label>().Font(font).FontColor(TerminalPalette.Text),
            // The engine has no text colour for these, use TerminalText instead.
            E<RichTextLabel>().Font(font),
            E<Label>().Class("LabelKeyText").FontColor(TerminalPalette.Dim),
            E<Label>().Class(TerminalClass.Title).Font(font).FontColor(TerminalPalette.Bright),
            E<Label>().Class(TerminalClass.Key).Font(font).FontColor(TerminalPalette.Dim),
            E<Label>().Class(TerminalClass.Value).Font(font).FontColor(TerminalPalette.Bright),
            E<Label>().Class(TerminalClass.Hint).Font(font).FontColor(TerminalPalette.Dim),
            E<Label>().Class(TerminalClass.Warning).Font(font).FontColor(TerminalPalette.Amber),
            E<Label>().Class(TerminalClass.Danger).Font(font).FontColor(TerminalPalette.Red),
            E<Label>().Class(TerminalClass.Big).Font(sheet.GetTerminalFont(24)).FontColor(TerminalPalette.Bright),
        ]);
    }

    private static void AddPartRules(List<StyleRule> rules)
    {
        rules.AddRange([
            E<PanelContainer>().Class(TerminalClass.Row).Panel(new StyleBoxFlat(Color.Transparent)
            {
                BorderColor = TerminalPalette.GlassHover,
                BorderThickness = new Thickness(0, 0, 0, 1),
            }),
            E<StripeBack>().Prop(StripeBack.StylePropertyBackground, new StyleBoxEmpty()),
            E<PanelContainer>().Class(TerminalClass.Block).Panel(Outline(TerminalPalette.Glass, TerminalPalette.Line, 8, 6)),
            E<Separator>().Prop(Separator.StylePropertyColor, TerminalPalette.Line),
            E<Separator>().Class(StyleClass.LowDivider).Prop(Separator.StylePropertyColor, TerminalPalette.Line),
            E<Separator>().Class(StyleClass.HighDivider).Prop(Separator.StylePropertyColor, TerminalPalette.Dim),
        ]);
    }

    private static void AddChatRules(List<StyleRule> rules, TerminalStylesheet sheet)
    {
        var input = new StyleBoxFlat(TerminalPalette.GlassField)
        {
            BorderColor = TerminalPalette.Dim,
            BorderThickness = new Thickness(0, 0, 0, 1),
        };

        input.SetContentMarginOverride(StyleBox.Margin.Horizontal, 4);

        rules.AddRange([
            // The opacity setting fades this texture.
            E<ChatBox>().ParentOf(E<PanelContainer>()).Panel(DeviceSheetlet.Box(sheet, "monitor.png", 16)),
            E<PanelContainer>().Class(ChatInputBox.StyleClassChatPanel).Panel(input),
            // The key of an open popup is only half lit, dark text would drown on it.
            E<PanelContainer>().Class(ChatInputBox.StyleClassChatPanel)
                .ParentOf(E<BoxContainer>())
                .ParentOf(Key().Class(TerminalClass.ListKey).PseudoPressed())
                .ParentOf(E<Label>())
                .FontColor(TerminalPalette.Bright),
            // Messages are read at a glance and at length, so they keep the usual font.
            E<CustomOutputPanel>().Prop("font", sheet.BaseFont.GetFont(12)),
        ]);
    }

    private static MutableSelectorElement Key()
    {
        return E<ContainerButton>().Class(ContainerButton.StyleClassButton);
    }

    private static StyleBoxFlat Outline(Color fill, Color line, float horizontal, float vertical)
    {
        var box = Flat(fill, horizontal, vertical);
        box.BorderColor = line;
        box.BorderThickness = new Thickness(1);
        return box;
    }

    private static StyleBoxFlat Flat(Color fill, float horizontal, float vertical)
    {
        var box = new StyleBoxFlat(fill);
        box.SetContentMarginOverride(StyleBox.Margin.Horizontal, horizontal);
        box.SetContentMarginOverride(StyleBox.Margin.Vertical, vertical);
        return box;
    }

    private static StyleBoxFlat Grabber(Color color, bool vertical)
    {
        var box = new StyleBoxFlat(color);
        box.SetContentMarginOverride(StyleBox.Margin.Top, 10);
        box.SetContentMarginOverride(StyleBox.Margin.Left, vertical ? 10 : 0);
        return box;
    }
}
