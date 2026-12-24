// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.Stylesheets; // BW
using Content.Goobstation.Common.Research;
using Content.Shared.Research.Prototypes;

namespace Content.Goobstation.Client.Research.UI;

[GenerateTypedNameReferences]
public sealed partial class FancyResearchConsoleItem : LayoutContainer
{
    // Public fields
    public TechnologyPrototype Prototype;
    public Action<TechnologyPrototype, ResearchAvailability>? SelectAction;
    public ResearchAvailability Availability;

    // Some visuals
    // BW start
    public Color Color = TerminalPalette.Glass;
    public Color BorderColor = TerminalPalette.Line;
    public Color HoveredColor = TerminalPalette.GlassHover;
    // BW end

    public FancyResearchConsoleItem(TechnologyPrototype proto, SpriteSystem sprite, ResearchAvailability availability)
    {
        RobustXamlLoader.Load(this);
        IoCManager.InjectDependencies(this);

        Availability = availability;
        Prototype = proto;

        ResearchDisplay.Texture = sprite.Frame0(proto.Icon);
        Button.OnPressed += Selected;
        Button.OnDrawModeChanged += UpdateColor;

        // BW start: the legend takes them from the same place
        (Color, HoveredColor, BorderColor) = ColorsOf(availability);
        Button.OnMouseEntered += _ => OnHover?.Invoke(this, true);
        Button.OnMouseExited += _ => OnHover?.Invoke(this, false);
        // BW end

        UpdateColor();
    }

    // BW start
    public Action<FancyResearchConsoleItem, bool>? OnHover;

    public static (Color Back, Color Hovered, Color Border) ColorsOf(ResearchAvailability availability)
    {
        return availability switch
        {
            // Lit when done, amber when it can be bought, plain when points are missing, dark otherwise
            ResearchAvailability.Researched => (TerminalPalette.Line, TerminalPalette.Dim, TerminalPalette.Text),
            ResearchAvailability.Available => (TerminalPalette.GlassHover, TerminalPalette.Line, TerminalPalette.Amber),
            ResearchAvailability.PrereqsMet => (TerminalPalette.GlassField, TerminalPalette.GlassHover, TerminalPalette.Dim),
            _ => (TerminalPalette.Glass, TerminalPalette.GlassHover, TerminalPalette.Red),
        };
    }
    // BW end

    private void UpdateColor()
    {
        var panel = (StyleBoxFlat) Panel.PanelOverride!;
        panel.BackgroundColor = Button.IsHovered ? HoveredColor : Color;

        panel.BorderColor = BorderColor;
    }

    protected override void ExitedTree()
    {
        base.ExitedTree();

        Button.OnPressed -= Selected;
    }

    private void Selected(BaseButton.ButtonEventArgs args)
    {
        SelectAction?.Invoke(Prototype, Availability);
    }

    public void SetScale(float scale)
    {
        var box = (BoxContainer) GetChild(0)!;
        box.SetSize = new Vector2(80 * scale, 80 * scale);
    }
}

public sealed class DrawButton : Button
{
    public event Action? OnDrawModeChanged;

    public DrawButton()
    {
    }

    protected override void DrawModeChanged()
    {
        OnDrawModeChanged?.Invoke();
    }
}
