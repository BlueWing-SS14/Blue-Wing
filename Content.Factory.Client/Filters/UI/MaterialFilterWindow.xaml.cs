// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.UserInterface.Controls;
using Content.Factory.Shared.Filters;
using Content.Shared.Materials;
using Robust.Shared.Timing;

namespace Content.Factory.Client.Filters.UI;

[GenerateTypedNameReferences]
public sealed partial class MaterialFilterWindow : FancyWindow
{
    [Dependency] private IEntityManager _ent = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    private SpriteSystem _sprite = default!;

    public event Action? OnInvert;
    public event Action<ProtoId<MaterialPrototype>>? OnToggle;

    private MaterialFilterComponent _comp = default!;
    private List<(ProtoId<MaterialPrototype>, string, ContainerButton)> _materials = new();

    public MaterialFilterWindow()
    {
        IoCManager.InjectDependencies(this);
        RobustXamlLoader.Load(this);

        _sprite = _ent.System<SpriteSystem>();

        InvertButton.OnPressed += _ => OnInvert?.Invoke();
        Search.OnTextChanged += _ => UpdateSearch(Search.Text);

        foreach (var proto in _proto.EnumeratePrototypes<MaterialPrototype>())
        {
            var id = proto.ID;
            var name = Loc.GetString(proto.Name);

            var icon = new TextureRect()
            {
                Texture = _sprite.Frame0(proto.Icon),
                // BW start: smaller, the list is long
                SetSize = new(32, 32),
                Stretch = TextureRect.StretchMode.KeepAspectCentered,
                Margin = new(4, 0)
                // BW end
            };
            var label = new Label()
            {
                Text = name,
                ClipText = true, // BW
                HorizontalExpand = true // BW
            };
            var button = new ContainerButton()
            {
                StyleClasses = { ContainerButton.StyleClassButton, Content.Client.Stylesheets.DeviceClass.Row }, // BW
                HorizontalExpand = true,
                ToggleMode = true
            };
            button.OnPressed += _ => OnToggle?.Invoke(id);
            button.AddChild(new BoxContainer { Children = { icon, label } }); // BW

            _materials.Add((id, name.ToLowerInvariant(), button));
            Materials.AddChild(button);
        }
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        Update();
    }

    public void SetComp(MaterialFilterComponent comp)
    {
        _comp = comp;
        Update();
    }

    private void Update()
    {
        InvertButton.Text = Loc.GetString(_comp.Inverted ? "bw-device-filter-deny" : "bw-device-filter-allow"); // BW: was only in English
        var whitelist = _comp.Whitelist;
        foreach (var (id, _, button) in _materials)
        {
            button.Pressed = whitelist.Contains(id);
        }
    }

    private void UpdateSearch(string query)
    {
        query = query.Trim().ToLowerInvariant();
        var empty = string.IsNullOrEmpty(query);
        foreach (var (_, name, button) in _materials)
        {
            button.Visible = empty || name.Contains(query);
        }
    }
}
