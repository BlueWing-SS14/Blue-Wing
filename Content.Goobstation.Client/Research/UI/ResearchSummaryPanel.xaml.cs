// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Client._BW.Terminal;
using Content.Client.Stylesheets;
using Content.Goobstation.Common.Research;
using Content.Shared.Research.Prototypes;

namespace Content.Goobstation.Client.Research.UI;

/// <summary>
///     What the connected research server has got so far.
/// </summary>
[GenerateTypedNameReferences]
public sealed partial class ResearchSummaryPanel : Control
{
    [Dependency] private IEntityManager _entity = default!;
    [Dependency] private IPrototypeManager _prototype = default!;

    private readonly SpriteSystem _sprite;

    public ResearchSummaryPanel()
    {
        RobustXamlLoader.Load(this);
        IoCManager.InjectDependencies(this);
        _sprite = _entity.System<SpriteSystem>();
        TechnologyName.TextColor = TerminalPalette.Bright;
        foreach (var availability in Enum.GetValues<ResearchAvailability>())
        {
            var (back, _, border) = FancyResearchConsoleItem.ColorsOf(availability);
            Legend.AddChild(new BoxContainer
            {
                SeparationOverride = 10,
                Children =
                {
                    new PanelContainer
                    {
                        PanelOverride = new StyleBoxFlat(back) { BorderColor = border, BorderThickness = new Thickness(1) },
                        SetSize = new Vector2(20, 20),
                    },
                    new Label { Text = NameOf(availability), VerticalAlignment = VAlignment.Center },
                },
            });
        }
    }

    /// <summary>The technology in place of the legend.</summary>
    public TechnologyPrototype? Shown { get; private set; }

    private static string NameOf(ResearchAvailability availability)
    {
        return Loc.GetString(availability switch
        {
            ResearchAvailability.Researched => "bw-terminal-research-state-done",
            ResearchAvailability.Available => "bw-terminal-research-state-ready",
            ResearchAvailability.PrereqsMet => "bw-terminal-research-state-points",
            _ => "bw-terminal-research-state-locked",
        });
    }

    /// <summary>
    ///     Shows what a technology takes, or the legend again.
    /// </summary>
    public void ShowTechnology(TechnologyPrototype? technology, Dictionary<string, ResearchAvailability> technologies)
    {
        Shown = technology;
        Legend.Visible = technology == null;
        Technology.Visible = technology != null;
        HintSection.Title = Loc.GetString(technology == null ? "bw-terminal-research-legend" : "bw-terminal-research-tech");
        Prerequisites.RemoveAllChildren();
        if (technology == null)
            return;

        TechnologyName.SetMessage(Loc.GetString(technology.Name));
        Cost.Value = Loc.GetString("research-console-tech-cost-label", ("cost", technology.Cost));
        State.Value = NameOf(technologies.GetValueOrDefault(technology.ID, ResearchAvailability.Unavailable));
        PrerequisitesHead.Visible = technology.TechnologyPrerequisites.Count > 0;
        foreach (var id in technology.TechnologyPrerequisites)
        {
            var done = technologies.GetValueOrDefault(id, ResearchAvailability.Unavailable) == ResearchAvailability.Researched;
            Prerequisites.AddChild(new Label
            {
                Text = Loc.GetString(done ? "bw-terminal-research-met" : "bw-terminal-research-missing", ("name", Loc.GetString(_prototype.Index(id).Name))),
                FontColorOverride = done ? TerminalPalette.Text : TerminalPalette.Red,
                ClipText = true,
            });
        }
    }

    /// <param name="server">Null when the console is not connected to any.</param>
    public void Update(string? server, Dictionary<string, ResearchAvailability> technologies, List<ProtoId<TechDisciplinePrototype>> disciplines)
    {
        ServerName.Text = server ?? Loc.GetString("bw-terminal-research-no-server");
        DisciplineSection.Visible = server != null && disciplines.Count > 0;
        Disciplines.RemoveAllChildren();

        if (server == null)
        {
            Researched.Value = Available.Value = Loc.GetString("bw-terminal-map-none");
            return;
        }

        Researched.Value = Loc.GetString("bw-terminal-research-count",
            ("count", technologies.Values.Count(x => x == ResearchAvailability.Researched)),
            ("total", technologies.Count));
        Available.Value = technologies.Values.Count(x => x == ResearchAvailability.Available).ToString();

        foreach (var id in disciplines)
        {
            var discipline = _prototype.Index(id);
            var total = 0;
            var done = 0;
            foreach (var (tech, availability) in technologies)
            {
                var proto = _prototype.Index<TechnologyPrototype>(tech);
                if (proto.Discipline != id || proto.Hidden)
                    continue;

                total++;
                if (availability == ResearchAvailability.Researched)
                    done++;
            }

            Disciplines.AddChild(new BoxContainer
            {
                SeparationOverride = 8,
                Children =
                {
                    new TextureRect
                    {
                        Texture = _sprite.Frame0(discipline.Icon),
                        TextureScale = new Vector2(2, 2),
                        VerticalAlignment = VAlignment.Center,
                    },
                    new Label
                    {
                        Text = Loc.GetString(discipline.Name),
                        HorizontalExpand = true,
                        ClipText = true,
                        VerticalAlignment = VAlignment.Center,
                    },
                    new TerminalGauge { Low = 0, Level = total == 0 ? 0 : (float) done / total },
                },
            });
        }
    }
}
