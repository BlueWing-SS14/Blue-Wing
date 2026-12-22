// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.Stylesheets;
using Content.Trauma.Common.Knowledge.Prototypes;

namespace Content.Trauma.Client.Knowledge.UI;

[GenerateTypedNameReferences]
public sealed partial class KnowledgeTab : Control
{
    [Dependency] private IEntitySystemManager _system = default!;
    private readonly KnowledgeSystem _knowledge;
    private readonly SpriteSystem _sprite;
    [Dependency] private IPrototypeManager _proto = default!;

    /// <summary>Categories the player has folded. The list is built anew on every change.</summary>
    private readonly HashSet<string> _folded = new();

    public KnowledgeTab()
    {
        RobustXamlLoader.Load(this);
        IoCManager.InjectDependencies(this);

        _knowledge = _system.GetEntitySystem<KnowledgeSystem>();
        _sprite = _system.GetEntitySystem<SpriteSystem>();
    }

    // TODO: update UI whenever knowledge changes
    /// <summary>
    /// Updates the specificied knowledge tab with the player's current martial arts knowledge.
    /// </summary>
    public void UpdateKnowledgeTab(EntityUid player)
    {
        TabContainer.SetTabTitle(this, Loc.GetString("trauma-knowledge-title"));

        foreach (var child in KnowledgeBox.Children)
        {
            if (child is not Collapsible { Name: { } id } category)
                continue;
            if (category.BodyVisible)
                _folded.Remove(id);
            else
                _folded.Add(id);
        }

        KnowledgeBox.RemoveAllChildren();
        KnowledgePlaceholder.Visible = true;

        if (_knowledge.GrabAllKnowledge(player) is not { } groups)
            return;

        KnowledgePlaceholder.Visible = false;
        KnowledgeBox.SeparationOverride = 4;
        foreach (var (groupId, conditions) in groups)
        {
            var boxContainer = new BoxContainer
            {
                Orientation = BoxContainer.LayoutOrientation.Horizontal,
                ToolTip = conditions.Desc,
                MouseFilter = MouseFilterMode.Pass, // for the tooltip to exist
            };

            var textRect = new TextureRect
            {
                Margin = new Thickness(0, 2, 10, 0),
                VerticalAlignment = VAlignment.Top,
            };
            if (conditions.Sprite is { } sprite)
                textRect.Texture = _sprite.Frame0(sprite);

            var box = new BoxContainer
            {
                Orientation = BoxContainer.LayoutOrientation.Vertical,
                HorizontalExpand = true,
                SeparationOverride = 2,
            };

            var skillText = new RichTextLabel
            {
                Text = conditions.Name,
                Modulate = conditions.Color,
            };

            var masteryText = new Label
            {
                Text = conditions.LevelString,
                ClipText = true,
                StyleClasses = { DeviceClass.Marking },
            };

            var progressBar = new ProgressBar
            {
                MinValue = 0,
                MaxValue = conditions.ExpCost,
                Value = conditions.CurrentExp,
                SetHeight = 12,
            };

            box.AddChild(skillText);
            box.AddChild(masteryText);
            box.AddChild(progressBar);
            boxContainer.AddChild(textRect);
            boxContainer.AddChild(box);

            //Find category.
            Collapsible? groupContainer = null;
            foreach (Control? child in KnowledgeBox.Children)
            {
                if (child is not Collapsible childNotNull || childNotNull.Name != groupId.Id)
                    continue;

                groupContainer = childNotNull;
            }

            // Create category if it doesnt exist
            if (groupContainer is not { })
            {
                var body = new CollapsibleBody();
                var innerStack = new BoxContainer
                {
                    Orientation = BoxContainer.LayoutOrientation.Vertical,
                    Name = "InnerStack",
                    SeparationOverride = 10,
                    Margin = new Thickness(6, 6, 6, 10),
                };
                body.AddChild(innerStack);
                groupContainer = new Collapsible(Loc.GetString(_proto.Index(groupId).Name), body)
                {
                    Name = groupId.Id,
                    BodyVisible = !_folded.Contains(groupId.Id),
                };
                KnowledgeBox.AddChild(groupContainer);
            }

            // Add skill to category.
            groupContainer.Body?.GetChild(0)?.AddChild(boxContainer);
        }
    }
}
