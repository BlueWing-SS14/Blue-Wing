// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Diagnostics.CodeAnalysis;
using Content.Trauma.Common.Patrons;
using Robust.Client.UserInterface.RichText;

namespace Content.Trauma.Client.Patrons;

/// <summary>
/// Shows an <see cref="OocIconPrototype"/> in rich text: <c>[oocicon src="IconId"/]</c>.
/// </summary>
public sealed partial class OocIconTag : IMarkupTagHandler
{
    [Dependency] private IPrototypeManager _prototype = default!;

    public string Name => "oocicon";

    public bool TryCreateControl(MarkupNode node, [NotNullWhen(true)] out Control? control)
    {
        control = null;
        if (!node.Attributes.TryGetValue("src", out var id) ||
            id.StringValue is not { } src ||
            !_prototype.TryIndex<OocIconPrototype>(src, out var oocIcon))
        {
            return false;
        }

        var icon = new AnimatedTextureRect
        {
            SetWidth = 20,
            SetHeight = 20,
            MouseFilter = Control.MouseFilterMode.Stop,
            ToolTip = Loc.GetString(oocIcon.Name),
        };
        icon.DisplayRect.Stretch = TextureRect.StretchMode.Scale;
        icon.SetFromSpriteSpecifier(oocIcon.Icon);

        control = icon;
        return true;
    }
}
