// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.UserInterface.Controls;
using Content.Factory.Shared.Plumbing;
using Content.Shared.Chemistry.Reagent;
using Robust.Client.UserInterface.CustomControls;

namespace Content.Factory.Client.Plumbing.UI;

[GenerateTypedNameReferences]
public sealed partial class PlumbingFilterWindow : FancyWindow
{
    [Dependency] private EntityManager _entMan = default!;
    [Dependency] private IPrototypeManager _proto = default!;

    public event Action<ProtoId<ReagentPrototype>?>? OnChange;

    private ProtoId<ReagentPrototype>? _current;
    private ProtoId<ReagentPrototype>? _selected;

    public PlumbingFilterWindow()
    {
        IoCManager.InjectDependencies(this);
        RobustXamlLoader.Load(this);

        ReagentList.OnItemSelected += args =>
        {
            _selected = (ProtoId<ReagentPrototype>) args.ItemList[args.ItemIndex].Metadata!;
            UpdateSelectButton();
        };
        ReagentList.OnItemDeselected += _ =>
        {
            _selected = null;
            UpdateSelectButton();
        };

        SearchBar.OnTextChanged += _ => UpdateReagentPrototypes(SearchBar.Text);
        SelectButton.OnPressed += _ =>
        {
            if (_current == _selected)
                return;

            _current = _selected;
            OnChange?.Invoke(_selected);
            UpdateSelectButton();
        };

        UpdateReagentPrototypes();
        UpdateSelectButton();
    }

    private void UpdateSelectButton()
    {
        SelectButton.Disabled = _selected == _current;
        // BW start: names are on the screen, they did not fit on the button
        CurrentLabel.Text = Describe(_current);
        SelectedLabel.Text = Describe(_selected);
        SelectButton.Text = Loc.GetString(_selected == null && _current != null ? "bw-device-plumbing-remove" : "bw-device-set");
    }

    private string Describe(ProtoId<ReagentPrototype>? reagent)
    {
        return reagent is {} id ? _proto.Index(id).LocalizedName : Loc.GetString("bw-device-plumbing-any");
    }
    // BW end

    private void UpdateReagentPrototypes(string? filter = null)
    {
        ReagentList.Clear();
        filter = filter?.Trim()?.ToLowerInvariant();
        var reagents = _proto.EnumeratePrototypes<ReagentPrototype>();
        foreach (var reagent in reagents)
        {
            var name = reagent.LocalizedName;
            if (!string.IsNullOrEmpty(filter) &&
               !reagent.ID.ToLowerInvariant().Contains(filter) &&
               !name.ToLowerInvariant().Contains(filter))
            {
                continue;
            }

            var item = new ItemList.Item(ReagentList)
            {
                Metadata = (ProtoId<ReagentPrototype>) reagent.ID,
                Text = name
            };

            ReagentList.Add(item);
        }
    }

    public void SetEntity(EntityUid uid)
    {
        if (!_entMan.TryGetComponent<PlumbingFilterComponent>(uid, out var comp))
            return;

        _current = comp.Filter;
        UpdateSelectButton();
    }
}
