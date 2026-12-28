// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.Examine;
using Content.Client.Stylesheets.Palette;
using Content.Client.Stylesheets.Sheetlets;
using Content.Client.Stylesheets.Stylesheets;
using Content.Client.UserInterface.Controls;
using Content.Client.UserInterface.Controls.FancyTree;
using Robust.Client.Graphics;
using Robust.Client.UserInterface;
using Robust.Client.UserInterface.Controls;
using Robust.Client.UserInterface.CustomControls;
using static Content.Client.Stylesheets.StylesheetHelpers;

namespace Content.Client.Stylesheets;

/// <summary>
///     Standard controls as parts of a device: windows are housings, buttons are keys, inputs and lists are screens.
///     Texture sizes and margins follow Tools/_BW/device_ui.py, which saves everything at twice its pixel size.
/// </summary>
[DeviceSheetlet]
public sealed class DeviceSheetlet : Sheetlet<DeviceStylesheet>
{
    /// <summary>
    ///     How far a key label drops when the key is pressed, in virtual pixels.
    /// </summary>
    internal const float KeyTravel = 2;

    private static readonly string[] KeyClasses =
    [
        StyleClass.ButtonOpenLeft,
        StyleClass.ButtonOpenRight,
        StyleClass.ButtonOpenBoth,
        StyleClass.ButtonSquare,
    ];

    public override StyleRule[] GetRules(DeviceStylesheet sheet, object config)
    {
        var rules = new List<StyleRule>();
        AddWindowRules(rules, sheet);
        AddKeyRules(rules, sheet);
        AddPanelRules(rules, sheet);
        AddScreenRules(rules, sheet);
        AddTabRules(rules, sheet);
        AddIndicatorRules(rules, sheet);
        AddTextRules(rules, sheet);
        AddPartRules(rules, sheet);
        AddBodyRules(rules, sheet);
        return rules.ToArray();
    }

    #region Windows

    private static void AddWindowRules(List<StyleRule> rules, DeviceStylesheet sheet)
    {
        var housing = Box(sheet, "housing.png", 12);
        var header = Box(sheet, "header.png", 0);
        header.SetPatchMargin(StyleBox.Margin.Vertical, 2);
        var alertHeader = new StyleBoxTexture(header) { Texture = sheet.DeviceTexture("header_alert.png") };
        // DefaultWindow headers overlap the body by a few pixels.
        var defaultHeader = new StyleBoxTexture(header) { ExpandMarginBottom = 3 };
        var defaultAlertHeader = new StyleBoxTexture(alertHeader) { ExpandMarginBottom = 3 };

        var title = sheet.MarkingFont(12);

        rules.AddRange([
            E<FancyWindow>()
                .ParentOf(E<PanelContainer>().Class(StyleClass.BackgroundPanel))
                .Panel(housing)
                .Modulate(Color.White),
            E<PanelContainer>().Class("WindowHeadingBackground").Panel(header),
            E().Class(DefaultWindow.StyleClassWindowPanel).Panel(housing),
            E().Class(DefaultWindow.StyleClassWindowHeader).Panel(defaultHeader),
            E().Class(StyleClass.AlertWindowHeader).Panel(defaultAlertHeader),
            E().Class(StyleClass.BorderedWindowPanel).Panel(housing),

            E<Label>().Class("FancyWindowTitle").Font(title).FontColor(DevicePalettes.Accent),
            E<Label>().Class(DefaultWindow.StyleClassWindowTitle).Font(title).FontColor(DevicePalettes.Accent),
            E<Label>().Class("windowTitleAlert").Font(title).FontColor(DevicePalettes.Text),

            // The close button is a small red key.
            E<TextureButton>()
                .Class(DefaultWindow.StyleClassWindowCloseButton)
                .Prop(TextureButton.StylePropertyTexture, sheet.DeviceTexture("close.png")),
            E<TextureButton>().Class(DefaultWindow.StyleClassWindowCloseButton).PseudoNormal().Modulate(Color.FromHex("#D0D0D0")),
            E<TextureButton>().Class(DefaultWindow.StyleClassWindowCloseButton).PseudoHovered().Modulate(Color.White),
            E<TextureButton>().Class(DefaultWindow.StyleClassWindowCloseButton).PseudoPressed().Modulate(Color.FromHex("#9A9A9A")),
            E<TextureButton>().Class(DefaultWindow.StyleClassWindowCloseButton).PseudoDisabled().Modulate(Color.FromHex("#5A5A5A")),
        ]);
    }

    #endregion

    #region Keys

    private static void AddKeyRules(List<StyleRule> rules, DeviceStylesheet sheet)
    {
        var key = Key(sheet, "key.png", 6, 6, 6, 8, top: 1, bottom: 5, horizontal: 12);
        var keyPressed = Key(sheet, "key_pressed.png", 6, 6, 8, 6, top: 1 + KeyTravel, bottom: 5 - KeyTravel, horizontal: 12);
        var small = Key(sheet, "key_small.png", 4, 4, 4, 6, top: 0, bottom: 3, horizontal: 4);
        var smallPressed = Key(sheet, "key_small_pressed.png", 4, 4, 6, 4, top: 2, bottom: 1, horizontal: 4);
        var big = Key(sheet, "key.png", 6, 6, 6, 8, top: 5, bottom: 9, horizontal: 16);
        var bigPressed = Key(sheet, "key_pressed.png", 6, 6, 8, 6, top: 5 + KeyTravel, bottom: 9 - KeyTravel, horizontal: 16);

        rules.Add(CButton().Box(key));
        rules.Add(CButton().PseudoPressed().Box(keyPressed));
        foreach (var cls in KeyClasses)
        {
            rules.Add(CButton().Class(cls).Box(key));
            rules.Add(CButton().Class(cls).PseudoPressed().Box(keyPressed));
        }

        rules.AddRange([
            CButton().Class(StyleClass.ButtonSmall).Box(small),
            CButton().Class(StyleClass.ButtonSmall).PseudoPressed().Box(smallPressed),
            CButton().Class(StyleClass.ButtonBig).Box(big),
            CButton().Class(StyleClass.ButtonBig).PseudoPressed().Box(bigPressed),
            CButton().Class(StyleClass.ButtonBig).ParentOf(E<Label>()).Font(sheet.MarkingFont(12)),

            // A latched key lights its label, a dead one fades it.
            CButton().PseudoPressed().ParentOf(E<Label>()).FontColor(DevicePalettes.Accent),
            CButton().PseudoDisabled().ParentOf(E<Label>()).FontColor(DevicePalettes.TextFaint),
            CButton().PseudoDisabled().ParentOf(E()).ParentOf(E<Label>()).FontColor(DevicePalettes.TextFaint),
        ]);

        KeyTints(rules, sheet.PrimaryPalette, null);
        KeyTints(rules, sheet.PositivePalette, StyleClass.Positive);
        KeyTints(rules, sheet.NegativePalette, StyleClass.Negative);

        AddMenuButtonRules(rules, sheet);
    }

    /// <summary>
    ///     The top bar: big square keys that stay down while their window is open.
    /// </summary>
    private static void AddMenuButtonRules(List<StyleRule> rules, DeviceStylesheet sheet)
    {
        var key = Key(sheet, "key.png", 6, 6, 6, 8, top: 0, bottom: 4, horizontal: 0);
        key.SetPadding(StyleBox.Margin.All, 0);
        var keyPressed = Key(sheet, "key_pressed.png", 6, 6, 8, 6, top: KeyTravel, bottom: 4 - KeyTravel, horizontal: 0);
        keyPressed.SetPadding(StyleBox.Margin.All, 0);

        string?[] classes = [null, ..KeyClasses];
        foreach (var cls in classes)
        {
            rules.Add(E<MenuButton>().MaybeClass(cls).Box(key));
            rules.Add(E<MenuButton>().MaybeClass(cls).PseudoPressed().Box(keyPressed));
        }

        foreach (var (palette, cls) in new (ColorPalette, string?)[]
                 {
                     (sheet.PrimaryPalette, null),
                     (sheet.PositivePalette, StyleClass.Positive),
                     (sheet.NegativePalette, StyleClass.Negative),
                 })
        {
            rules.AddRange([
                E<MenuButton>().MaybeClass(cls).PseudoNormal().Modulate(KeyTint(palette.Element)),
                E<MenuButton>().MaybeClass(cls).PseudoHovered().Modulate(KeyTint(palette.HoveredElement)),
                E<MenuButton>().MaybeClass(cls).PseudoPressed().Modulate(KeyTint(palette.PressedElement)),
                E<MenuButton>().MaybeClass(cls).PseudoDisabled().Modulate(KeyTint(palette.DisabledElement)),
            ]);
        }

        rules.AddRange([
            E<Label>().Class(MenuButton.StyleClassLabelTopButton).Font(sheet.MarkingFont(12)).FontColor(DevicePalettes.Text),
            E<MenuButton>().PseudoPressed().ParentOf(E<Label>()).FontColor(DevicePalettes.Accent),
        ]);
    }

    private static void KeyTints(List<StyleRule> rules, ColorPalette palette, string? styleClass)
    {
        rules.AddRange([
            CButton().MaybeClass(styleClass).PseudoNormal().Prop(Control.StylePropertyModulateSelf, KeyTint(palette.Element)),
            CButton().MaybeClass(styleClass).PseudoHovered().Prop(Control.StylePropertyModulateSelf, KeyTint(palette.HoveredElement)),
            CButton().MaybeClass(styleClass).PseudoPressed().Prop(Control.StylePropertyModulateSelf, KeyTint(palette.PressedElement)),
            CButton().MaybeClass(styleClass).PseudoDisabled().Prop(Control.StylePropertyModulateSelf, KeyTint(palette.DisabledElement)),
        ]);
    }

    /// <summary>
    ///     Modulate that makes the face of a grey key texture come out as <paramref name="face"/>.
    /// </summary>
    public static Color KeyTint(Color face)
    {
        return new Color(face.R / DeviceStylesheet.KeyFace, face.G / DeviceStylesheet.KeyFace, face.B / DeviceStylesheet.KeyFace, face.A);
    }

    /// <summary>
    ///     A key box. Patch margins keep the rim and lip from stretching; content margins put the label on the face,
    ///     and a pressed key moves it down by <see cref="KeyTravel"/>.
    /// </summary>
    internal static StyleBoxTexture Key(DeviceStylesheet sheet, string texture,
        float patchLeft, float patchRight, float patchTop, float patchBottom,
        float top, float bottom, float horizontal)
    {
        var box = new StyleBoxTexture
        {
            Texture = sheet.DeviceTexture(texture),
            PatchMarginLeft = patchLeft,
            PatchMarginRight = patchRight,
            PatchMarginTop = patchTop,
            PatchMarginBottom = patchBottom,
        };
        box.SetPadding(StyleBox.Margin.All, 1);
        box.SetContentMarginOverride(StyleBox.Margin.Top, top);
        box.SetContentMarginOverride(StyleBox.Margin.Bottom, bottom);
        box.SetContentMarginOverride(StyleBox.Margin.Horizontal, horizontal);
        return box;
    }

    private static MutableSelectorElement CButton()
    {
        return E<ContainerButton>().Class(ContainerButton.StyleClassButton);
    }

    #endregion

    #region Panels

    private static void AddPanelRules(List<StyleRule> rules, DeviceStylesheet sheet)
    {
        var plate = Box(sheet, "plate.png", 4);
        var well = Box(sheet, "well.png", 4);
        var stripe = Box(sheet, "stripe.png", 0);
        stripe.SetPatchMargin(StyleBox.Margin.Vertical, 4);

        rules.AddRange([
            E().Class(StyleClass.BackgroundPanel).Panel(plate).Modulate(Color.White),
            E().Class(StyleClass.BackgroundPanelOpenLeft).Panel(plate).Modulate(Color.White),
            E().Class(StyleClass.BackgroundPanelOpenRight).Panel(plate).Modulate(Color.White),
            E().Class(StyleClass.BackgroundPanelDark).Panel(well).Modulate(Color.White),
            E<PanelContainer>().Class("AngleRect").Panel(plate),
            E<PanelContainer>().Class("BackgroundDark").Panel(well),
            E<PanelContainer>().Class(StyleClass.PanelLight).Panel(new StyleBoxFlat(DevicePalettes.Plate)),
            E<PanelContainer>().Class(StyleClass.PanelDark).Panel(new StyleBoxFlat(DevicePalettes.Header)),
            E<PanelContainer>().Class(StyleClass.PanelDeep).Panel(well),
            E<PanelContainer>().Class(StyleClass.PanelInsetDark).Panel(well),
            E<PanelContainer>().Class(StyleClass.PanelInsetDeep).Panel(well),
            E<PanelContainer>().Class(OptionButton.StyleClassOptionsBackground).Panel(plate),

            // All device palettes share one background, so coloured panels take a colour of their own.
            E<PanelContainer>().Class(StyleClass.Highlight).Panel(new StyleBoxFlat(DevicePalettes.AccentDim)),
            E<PanelContainer>().Class(StyleClass.Positive).Panel(new StyleBoxFlat(DevicePalettes.Good.DisabledElement)),
            E<PanelContainer>().Class(StyleClass.Negative).Panel(new StyleBoxFlat(DevicePalettes.Bad.DisabledElement)),

            E<StripeBack>().Prop(StripeBack.StylePropertyBackground, stripe),
            E<StripeBack>().Class(DeviceClass.Well).Prop(StripeBack.StylePropertyBackground, well),
        ]);
    }

    #endregion

    #region Screens

    private static void AddScreenRules(List<StyleRule> rules, DeviceStylesheet sheet)
    {
        var lineEdit = Screen(sheet);
        lineEdit.SetContentMarginOverride(StyleBox.Margin.Horizontal, 6);
        lineEdit.SetContentMarginOverride(StyleBox.Margin.Vertical, 3);

        var list = Screen(sheet);
        list.SetContentMarginOverride(StyleBox.Margin.All, 2);

        var tooltip = Box(sheet, "tooltip.png", 4);
        tooltip.SetContentMarginOverride(StyleBox.Margin.Horizontal, 7);
        tooltip.SetContentMarginOverride(StyleBox.Margin.Vertical, 3);

        rules.AddRange([
            E<LineEdit>()
                .Prop(LineEdit.StylePropertyStyleBox, lineEdit)
                .Prop("font-color", DevicePalettes.Phosphor)
                .Prop(LineEdit.StylePropertyCursorColor, DevicePalettes.Phosphor)
                .Prop(LineEdit.StylePropertySelectionColor, DevicePalettes.PhosphorDim.WithAlpha(0.6f)),
            E<LineEdit>().Class(LineEdit.StyleClassLineEditNotEditable).Prop("font-color", DevicePalettes.TextDim),
            E<LineEdit>().Pseudo(LineEdit.StylePseudoClassPlaceholder).Prop("font-color", DevicePalettes.PhosphorSoft),
            E<TextEdit>().Pseudo(TextEdit.StylePseudoClassPlaceholder).Prop("font-color", DevicePalettes.PhosphorSoft),

            E<ItemList>()
                .Prop(ItemList.StylePropertyBackground, list)
                .Prop(ItemList.StylePropertyItemBackground, ListItem(Color.Transparent))
                .Prop(ItemList.StylePropertyDisabledItemBackground, ListItem(DevicePalettes.Well))
                .Prop(ItemList.StylePropertySelectedItemBackground, ListItem(DevicePalettes.Selection)),
            TreeRow(TreeItem.StyleClassEvenRow, DevicePalettes.Screen),
            TreeRow(TreeItem.StyleClassOddRow, DevicePalettes.Well),
            TreeRow(TreeItem.StyleClassSelected, DevicePalettes.Selection),
            E<ContainerButton>()
                .Identifier(TreeItem.StyleIdentifierTreeButton)
                .Pseudo(ContainerButton.StylePseudoClassHover)
                .Prop(ContainerButton.StylePropertyStyleBox, new StyleBoxFlat(DevicePalettes.Header)),

            E<Tooltip>().Prop(Tooltip.StylePropertyPanel, tooltip),
            E<PanelContainer>().Class(StyleClass.TooltipPanel).Panel(tooltip).Modulate(Color.White),
            E<PanelContainer>().Class(ExamineSystem.StyleClassEntityTooltip).Panel(tooltip),
            E<RichTextLabel>().Class(StyleClass.TooltipTitle).Font(sheet.MarkingFont(12)),
        ]);
    }

    #endregion

    #region Tabs

    private static void AddTabRules(List<StyleRule> rules, DeviceStylesheet sheet)
    {
        // Lamps and keys sit on metal, so the page is a plate and not a screen.
        var panel = Box(sheet, "plate.png", 4);
        panel.SetContentMarginOverride(StyleBox.Margin.All, 4);

        // Tabs are a row of keys and the open one stays latched down.
        var active = Key(sheet, "key_pressed.png", 6, 6, 8, 6, top: 1 + KeyTravel, bottom: 5 - KeyTravel, horizontal: 8);
        active.Modulate = KeyTint(sheet.PrimaryPalette.PressedElement);
        var inactive = Key(sheet, "key.png", 6, 6, 6, 8, top: 1, bottom: 5, horizontal: 8);
        inactive.Modulate = KeyTint(sheet.PrimaryPalette.Element);

        rules.Add(E<TabContainer>()
            .Prop(TabContainer.StylePropertyPanelStyleBox, panel)
            .Prop(TabContainer.StylePropertyTabStyleBox, active)
            .Prop(TabContainer.StylePropertyTabStyleBoxInactive, inactive)
            .Prop(TabContainer.stylePropertyTabFontColor, DevicePalettes.Accent)
            .Prop(TabContainer.StylePropertyTabFontColorInactive, DevicePalettes.TextSoft));
    }

    #endregion

    #region Indicators

    private static void AddIndicatorRules(List<StyleRule> rules, DeviceStylesheet sheet)
    {
        // Checkboxes are lamps.
        rules.AddRange([
            E<TextureRect>()
                .Class(CheckBox.StyleClassCheckBox)
                .Prop(TextureRect.StylePropertyTexture, sheet.DeviceTexture("led_off.png")),
            E<TextureRect>()
                .Class(CheckBox.StyleClassCheckBox)
                .Class(CheckBox.StyleClassCheckBoxChecked)
                .Prop(TextureRect.StylePropertyTexture, sheet.DeviceTexture("led_on.png")),
        ]);

        // Bars are rows of dim steel segments in a well.
        var barBack = Box(sheet, "well.png", 4);
        barBack.SetContentMarginOverride(StyleBox.Margin.Vertical, 14.5f);
        var barFill = new StyleBoxTexture
        {
            Texture = sheet.DeviceTexture("segment.png"),
            Mode = StyleBoxTexture.StretchMode.Tile,
        };
        barFill.SetContentMarginOverride(StyleBox.Margin.Vertical, 14.5f);
        rules.Add(E<ProgressBar>()
            .Prop(ProgressBar.StylePropertyBackground, barBack)
            .Prop(ProgressBar.StylePropertyForeground, barFill));

        // Sliders are faders: a slot and a small key riding in it.
        var groove = new StyleBoxTexture { Texture = sheet.DeviceTexture("groove.png") };
        groove.SetPatchMargin(StyleBox.Margin.Horizontal, 4);
        groove.SetPatchMargin(StyleBox.Margin.Vertical, 12);
        var grooveFill = new StyleBoxTexture(groove) { Texture = sheet.DeviceTexture("groove_fill.png") };
        var fader = new StyleBoxTexture
        {
            Texture = sheet.DeviceTexture("grabber.png"),
            Modulate = KeyTint(Color.FromHex("#4E5459")),
        };
        fader.SetPatchMargin(StyleBox.Margin.Horizontal, 4);
        fader.SetPatchMargin(StyleBox.Margin.Top, 4);
        fader.SetPatchMargin(StyleBox.Margin.Bottom, 6);
        fader.SetContentMarginOverride(StyleBox.Margin.Horizontal, 7);
        fader.SetContentMarginOverride(StyleBox.Margin.Vertical, 13);
        rules.Add(E<Slider>()
            .Prop(Slider.StylePropertyBackground, groove)
            .Prop(Slider.StylePropertyFill, grooveFill)
            .Prop(Slider.StylePropertyForeground, new StyleBoxEmpty())
            .Prop(Slider.StylePropertyGrabber, fader));

        // Colour sliders fill the whole recess, see DeviceColorSliders.
        rules.Add(E<ColorableSlider>().Prop(Slider.StylePropertyForeground, Box(sheet, "frame.png", 4)));

        AddScrollbarRules(rules, sheet);
        AddSwitchRules(rules, sheet);
    }

    private static void AddScrollbarRules(List<StyleRule> rules, DeviceStylesheet sheet)
    {
        const int size = ScrollbarSheetlet.DefaultGrabberSize;
        var texture = sheet.DeviceTexture("scroll_grabber.png");

        StyleBoxTexture Grabber(Color face, bool vertical)
        {
            var box = new StyleBoxTexture { Texture = texture, Modulate = KeyTint(face) };
            box.SetPatchMargin(StyleBox.Margin.Horizontal | StyleBox.Margin.Top, 4);
            box.SetPatchMargin(StyleBox.Margin.Bottom, 6);
            // The length does not grow with the interface scale but the patches do, it has to hold them at 200% too.
            const int length = 24;
            box.SetContentMarginOverride(StyleBox.Margin.Top, vertical ? length : size);
            box.SetContentMarginOverride(StyleBox.Margin.Bottom, 0);
            box.SetContentMarginOverride(StyleBox.Margin.Left, vertical ? size : length);
            box.SetContentMarginOverride(StyleBox.Margin.Right, 0);
            return box;
        }

        var normal = Color.FromHex("#363A3E");
        var hovered = Color.FromHex("#41464B");
        var grabbed = Color.FromHex("#4E5459");
        rules.AddRange([
            E<VScrollBar>().Prop(ScrollBar.StylePropertyGrabber, Grabber(normal, true)),
            E<VScrollBar>().PseudoHovered().Prop(ScrollBar.StylePropertyGrabber, Grabber(hovered, true)),
            E<VScrollBar>().PseudoPressed().Prop(ScrollBar.StylePropertyGrabber, Grabber(grabbed, true)),
            E<HScrollBar>().Prop(ScrollBar.StylePropertyGrabber, Grabber(normal, false)),
            E<HScrollBar>().PseudoHovered().Prop(ScrollBar.StylePropertyGrabber, Grabber(hovered, false)),
            E<HScrollBar>().PseudoPressed().Prop(ScrollBar.StylePropertyGrabber, Grabber(grabbed, false)),
        ]);
    }

    private static void AddSwitchRules(List<StyleRule> rules, DeviceStylesheet sheet)
    {
        var blank = sheet.DeviceTexture("blank.png");
        var thumb = KeyTint(Color.FromHex("#4E5459"));

        MutableSelector Part(string cls) => E<SwitchButton>().ParentOf(E<TextureRect>().Class(cls));
        MutableSelector PressedPart(string cls) => E<SwitchButton>().PseudoPressed().ParentOf(E<TextureRect>().Class(cls));
        MutableSelector DisabledPart(string cls) => E<SwitchButton>().PseudoDisabled().ParentOf(E<TextureRect>().Class(cls));

        rules.AddRange([
            Part(SwitchButton.StyleClassTrackFill)
                .Prop(TextureRect.StylePropertyTexture, sheet.DeviceTexture("switch_track.png"))
                .Modulate(Color.FromHex("#1A1C1D")),
            Part(SwitchButton.StyleClassTrackOutline).Prop(TextureRect.StylePropertyTexture, blank),
            Part(SwitchButton.StyleClassThumbFill)
                .Prop(TextureRect.StylePropertyTexture, sheet.DeviceTexture("thumb.png"))
                .Modulate(thumb),
            Part(SwitchButton.StyleClassThumbOutline).Prop(TextureRect.StylePropertyTexture, blank),
            Part(SwitchButton.StyleClassSymbol).Prop(TextureRect.StylePropertyTexture, blank),
            PressedPart(SwitchButton.StyleClassTrackFill).Modulate(DevicePalettes.PhosphorDim),
            PressedPart(SwitchButton.StyleClassSymbol).Prop(TextureRect.StylePropertyTexture, blank),
            DisabledPart(SwitchButton.StyleClassTrackFill).Modulate(DevicePalettes.Well),
            DisabledPart(SwitchButton.StyleClassThumbFill).Modulate(KeyTint(DevicePalettes.Key.DisabledElement)),
            E<SwitchButton>().PseudoPressed().PseudoDisabled()
                .ParentOf(E<TextureRect>().Class(SwitchButton.StyleClassTrackFill))
                .Modulate(DevicePalettes.Good.DisabledElement),
        ]);
    }

    #endregion

    #region Text

    private static void AddTextRules(List<StyleRule> rules, DeviceStylesheet sheet)
    {
        var page = Box(sheet, "page.png", 16);
        page.SetContentMarginOverride(StyleBox.Margin.All, 16);

        rules.AddRange([
            E<Label>().FontColor(DevicePalettes.Text),
            E<Label>().Class(StyleClass.LabelHeading).Font(sheet.MarkingFont(12)).FontColor(DevicePalettes.Accent),
            E<Label>().Class(StyleClass.LabelHeadingBigger).Font(sheet.MarkingFont(24)).FontColor(DevicePalettes.Accent),
            E<Label>().Class(StyleClass.LabelSubText).FontColor(DevicePalettes.TextDim),
            E<Label>().Class(StyleClass.LabelWeak).FontColor(DevicePalettes.TextDim),
            E<Label>().Class("LabelBig").Font(sheet.MarkingFont(12)).FontColor(DevicePalettes.Accent),
            // Field titles on consoles read as lettering printed on the panel.
            E<Label>().Class("StatusFieldTitle").Font(sheet.MarkingFont(12)).FontColor(DevicePalettes.TextDim),
            E<Label>().Class("CommsConsoleCharLimit").FontColor(DevicePalettes.TextDim),
            E<TextEdit>().Prop("font-color", DevicePalettes.Phosphor),

            // Paper is written on with ink, the field is a ruled frame on the sheet itself.
            E<PanelContainer>().Identifier("PaperDefaultBorder").Panel(page),
            E<TextEdit>()
                .Class("PaperLineEdit")
                .Prop(TextEdit.StylePropertyCursorColor, DevicePalettes.Ink)
                .Prop(TextEdit.StylePropertySelectionColor, DevicePalettes.InkDim.WithAlpha(0.35f))
                .Prop("font-color", DevicePalettes.Ink),
            // Some sheets are dark and written on in white.
            E<TextEdit>()
                .Class("PaperLineEdit")
                .Class(DeviceClass.PaperDark)
                .Prop(TextEdit.StylePropertyCursorColor, Color.White)
                .Prop("font-color", Color.White),
            E<PanelContainer>()
                .Identifier("PaperEditBackground")
                .Panel(new StyleBoxFlat(DevicePalettes.Ink.WithAlpha(0.05f))
                {
                    BorderColor = DevicePalettes.InkDim.WithAlpha(0.5f),
                    BorderThickness = new Thickness(1),
                    ContentMarginLeftOverride = 6,
                    ContentMarginRightOverride = 6,
                    ContentMarginTopOverride = 4,
                    ContentMarginBottomOverride = 4,
                }),
        ]);
    }

    #endregion

    #region Parts

    /// <summary>
    ///     Classes for building device faces in XAML, see <see cref="DeviceClass"/>. Unlike the restyled common
    ///     classes these come with inner margins, because nothing laid out for the old look depends on them.
    /// </summary>
    private static void AddPartRules(List<StyleRule> rules, DeviceStylesheet sheet)
    {
        var housing = Box(sheet, "housing.png", 12);
        housing.SetContentMarginOverride(StyleBox.Margin.All, 8);

        var plate = Box(sheet, "plate.png", 4);
        plate.SetContentMarginOverride(StyleBox.Margin.All, 6);

        var screen = Screen(sheet);
        screen.SetContentMarginOverride(StyleBox.Margin.Horizontal, 8);
        screen.SetContentMarginOverride(StyleBox.Margin.Vertical, 5);

        var well = Box(sheet, "well.png", 4);
        well.SetContentMarginOverride(StyleBox.Margin.All, 4);

        var nameplate = Box(sheet, "header.png", 0);
        nameplate.SetPatchMargin(StyleBox.Margin.Vertical, 2);
        nameplate.SetContentMarginOverride(StyleBox.Margin.Horizontal, 8);
        nameplate.SetContentMarginOverride(StyleBox.Margin.Vertical, 3);

        // Section headings are small nameplates screwed above their section.
        var heading = new StyleBoxTexture(nameplate) { PaddingTop = 4 };

        rules.AddRange([
            E<PanelContainer>().Class(DeviceClass.Housing).Panel(housing),
            E<PanelContainer>().Class(DeviceClass.Plate).Panel(plate),
            E<PanelContainer>().Class(DeviceClass.Screen).Panel(screen),
            E<PanelContainer>().Class(DeviceClass.Well).Panel(well),
            E<PanelContainer>().Class(DeviceClass.Nameplate).Panel(nameplate),
            E<NanoHeading>().ParentOf(E<PanelContainer>()).Panel(heading),

            E<Label>().Class(DeviceClass.Marking).Font(sheet.MarkingFont(12)).FontColor(DevicePalettes.TextDim),
            E<Label>().Class(DeviceClass.Readout).Font(sheet.MarkingFont(12)).FontColor(DevicePalettes.Accent),
            E<Label>().Class(DeviceClass.ReadoutGreen).Font(sheet.MarkingFont(12)).FontColor(DevicePalettes.Phosphor),
            E<Label>().Class(DeviceClass.ReadoutBig).Font(sheet.MarkingFont(24)).FontColor(DevicePalettes.Accent),

            E<Label>().Class(DeviceClass.ReadoutGreenBig).Font(sheet.MarkingFont(24)).FontColor(DevicePalettes.Phosphor),

            CButton().Class(DeviceClass.Row).Box(Row(Color.Transparent)),
            CButton().Class(DeviceClass.Row).PseudoHovered().Box(Row(DevicePalettes.Plate)),
            CButton().Class(DeviceClass.Row).PseudoPressed().Box(Row(DevicePalettes.Selection)),
            CButton().Class(DeviceClass.Row).PseudoNormal().Prop(Control.StylePropertyModulateSelf, Color.White),
            CButton().Class(DeviceClass.Row).PseudoHovered().Prop(Control.StylePropertyModulateSelf, Color.White),
            CButton().Class(DeviceClass.Row).PseudoPressed().Prop(Control.StylePropertyModulateSelf, Color.White),
            CButton().Class(DeviceClass.Row).PseudoDisabled().Prop(Control.StylePropertyModulateSelf, Color.White),

            E<ItemList>().Class(DeviceClass.Bare).Prop(ItemList.StylePropertyBackground, new StyleBoxEmpty()),

            // Dividers are seams in the metal, the highlighted one is a faint painted line.
            E<Separator>().Class(StyleClass.LowDivider).Prop(Separator.StylePropertyColor, Color.FromHex("#34373A")),
            E<Separator>().Class(StyleClass.HighDivider).Prop(Separator.StylePropertyColor, DevicePalettes.AccentDim),
            E<Separator>().Class(StyleClass.Highlight).Prop(Separator.StylePropertyColor, DevicePalettes.AccentDim),
        ]);
    }

    #endregion

    #region Bodies

    /// <summary>
    ///     Different kinds of equipment have different bodies, so windows can be told apart at a glance.
    /// </summary>
    private static void AddBodyRules(List<StyleRule> rules, DeviceStylesheet sheet)
    {
        foreach (var (cls, texture) in new[]
                 {
                     (DeviceClass.Cabinet, "body_cabinet.png"),
                     (DeviceClass.Machine, "body_machine.png"),
                     (DeviceClass.Handheld, "body_handheld.png"),
                     (DeviceClass.Slate, "body_slate.png"),
                     (DeviceClass.Folder, "body_folder.png"),
                 })
        {
            rules.Add(E<FancyWindow>().Class(cls)
                .ParentOf(E<PanelContainer>().Class(StyleClass.BackgroundPanel))
                .Panel(Body(sheet, texture)));

            var panel = Body(sheet, texture);
            panel.SetContentMarginOverride(StyleBox.Margin.All, 10);
            rules.Add(E<PanelContainer>().Class(cls).Panel(panel));
        }

        var paper = Body(sheet, "sheet.png");
        paper.SetContentMarginOverride(StyleBox.Margin.Horizontal, 12);
        paper.SetContentMarginOverride(StyleBox.Margin.Vertical, 8);

        // Cards lie in the shade until one is pulled out.
        var card = Body(sheet, "sheet.png");
        card.SetContentMarginOverride(StyleBox.Margin.All, 5);

        var hazard = Box(sheet, "hazard.png", 0);
        hazard.Mode = StyleBoxTexture.StretchMode.Tile;
        hazard.SetContentMarginOverride(StyleBox.Margin.All, 4);

        rules.AddRange([
            E<PanelContainer>().Class(DeviceClass.Sheet).Panel(paper),
            CButton().Class(DeviceClass.Card).Box(card),
            CButton().Class(DeviceClass.Card).PseudoPressed().Box(card),
            CButton().Class(DeviceClass.Card).PseudoNormal().Prop(Control.StylePropertyModulateSelf, new Color(0.62f, 0.62f, 0.62f)),
            CButton().Class(DeviceClass.Card).PseudoHovered().Prop(Control.StylePropertyModulateSelf, new Color(0.8f, 0.8f, 0.8f)),
            CButton().Class(DeviceClass.Card).PseudoPressed().Prop(Control.StylePropertyModulateSelf, Color.White),
            E<PanelContainer>().Class(DeviceClass.Hazard).Panel(hazard),
            E<PanelContainer>().Class(DeviceClass.Shade).Panel(new StyleBoxFlat(DevicePalettes.Header.WithAlpha(0.4f))),
            E<Label>().Class(DeviceClass.Ink).FontColor(DevicePalettes.Ink),
            E<Label>().Class(DeviceClass.InkDim).Font(sheet.MarkingFont(12)).FontColor(DevicePalettes.InkDim),
            E<Label>().Class(DeviceClass.InkHeading).Font(sheet.MarkingFont(12)).FontColor(DevicePalettes.InkRed),
            Band(DeviceClass.BandEngineering, DevicePalettes.BandEngineering),
            Band(DeviceClass.BandAtmos, DevicePalettes.BandAtmos),
            Band(DeviceClass.BandMedical, DevicePalettes.BandMedical),
            Band(DeviceClass.BandScience, DevicePalettes.BandScience),
            Band(DeviceClass.BandService, DevicePalettes.BandService),
        ]);

        StyleRule Band(string cls, Color color)
        {
            var paint = Box(sheet, "pda_band.png", 2);
            paint.Modulate = KeyTint(color);
            paint.SetContentMarginOverride(StyleBox.Margin.Vertical, 3);
            return E<PanelContainer>().Class(DeviceClass.Band).Class(cls).Panel(paint);
        }
    }

    /// <summary>
    ///     A body with wear on it, tiled so that the wear keeps its size.
    /// </summary>
    internal static StyleBoxTexture Body(DeviceStylesheet sheet, string texture)
    {
        var box = Box(sheet, texture, 16);
        box.Mode = StyleBoxTexture.StretchMode.Tile;
        return box;
    }

    #endregion

    #region Helpers

    /// <summary>
    ///     A nine-patch from the device textures that leaves layout alone: no content margins.
    /// </summary>
    internal static StyleBoxTexture Box(DeviceStylesheet sheet, string texture, float patch)
    {
        var box = new StyleBoxTexture { Texture = sheet.DeviceTexture(texture) };
        box.SetPatchMargin(StyleBox.Margin.All, patch);
        box.SetContentMarginOverride(StyleBox.Margin.All, 0);
        return box;
    }

    /// <summary>
    ///     A display with scanlines. Build each one here: copying a style box drops its tile mode and smears the lines.
    /// </summary>
    internal static StyleBoxTexture Screen(DeviceStylesheet sheet)
    {
        var box = Box(sheet, "screen.png", 4);
        box.Mode = StyleBoxTexture.StretchMode.Tile;
        return box;
    }

    private static StyleRule TreeRow(string styleClass, Color color)
    {
        return E<ContainerButton>()
            .Identifier(TreeItem.StyleIdentifierTreeButton)
            .Class(styleClass)
            .Prop(ContainerButton.StylePropertyStyleBox, new StyleBoxFlat(color));
    }

    /// <summary>
    ///     A line of a list with a seam under it.
    /// </summary>
    private static StyleBoxFlat Row(Color color)
    {
        var box = new StyleBoxFlat(color)
        {
            BorderColor = DevicePalettes.Plate,
            BorderThickness = new Thickness(0, 0, 0, 1),
        };
        box.SetContentMarginOverride(StyleBox.Margin.Vertical, 2);
        box.SetContentMarginOverride(StyleBox.Margin.Horizontal, 4);
        return box;
    }

    private static StyleBoxFlat ListItem(Color color)
    {
        var box = new StyleBoxFlat(color);
        box.SetContentMarginOverride(StyleBox.Margin.Vertical, 2);
        box.SetContentMarginOverride(StyleBox.Margin.Horizontal, 4);
        return box;
    }

    #endregion
}
