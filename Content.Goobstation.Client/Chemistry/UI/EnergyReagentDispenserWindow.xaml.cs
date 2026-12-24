// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Client._BW.Screen; // BW
using Content.Client.Stylesheets;
using Content.Client.UserInterface.Controls;
using Content.Goobstation.Shared.Chemistry;
using Content.Shared.Chemistry;
using Content.Shared.Chemistry.Components;
using Content.Shared.Chemistry.Reagent;
using Content.Shared.Chemistry.EntitySystems;
using Content.Shared.FixedPoint;
using Content.Shared.Power.Components;
using Content.Shared.Power.EntitySystems;
using Robust.Shared.Timing;
using static Robust.Client.UserInterface.Controls.BoxContainer;

namespace Content.Goobstation.Client.Chemistry.UI;

[GenerateTypedNameReferences]
public sealed partial class EnergyReagentDispenserWindow : FancyWindow
{
    [Dependency] private IEntityManager _ent = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    private SharedBatterySystem _battery = default!;
    private SharedSolutionContainerSystem _solution = default!;

    public event Action? OnEjectBeaker;
    public event Action? OnClearBeaker;
    public event Action<int>? OnSetAmount;
    public event Action<ProtoId<ReagentPrototype>>? OnDispenseReagent;

    private EnergyReagentDispenserComponent _comp = default!;
    private BatteryComponent _batteryComp = default!;
    private Entity<BatteryComponent?> _batteryEnt = default!;
    private EntityUid? _beaker;
    private FixedPoint2 _lastVolume = -1;
    private int _lastContentsHash;
    private float _batteryCharge = -1;
    private int _selectedAmount = -1;

    public EnergyReagentDispenserWindow()
    {
        RobustXamlLoader.Load(this);
        IoCManager.InjectDependencies(this);

        _battery = _ent.System<SharedBatterySystem>();
        _solution = _ent.System<SharedSolutionContainerSystem>();

        EjectButton.OnPressed += _ => OnEjectBeaker?.Invoke();
        ClearButton.OnPressed += _ => OnClearBeaker?.Invoke();
        AmountGrid.OnButtonPressed += s => OnSetAmount?.Invoke(int.Parse(s));
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        Update();
    }

    public void SetOwner(EntityUid uid, EnergyReagentDispenserComponent comp)
    {
        _comp = comp;
        _batteryComp = _ent.GetComponent<BatteryComponent>(uid);
        _batteryEnt = (uid, _batteryComp);

        SetupReagentsList();
        Update();
    }

    private void SetupReagentsList()
    {
        ReagentList.Children.Clear();

        foreach (var (id, cost) in _comp.Reagents)
        {
            var card = new EnergyReagentCardControl(_proto.Index(id), cost);
            card.OnPressed += id => OnDispenseReagent?.Invoke(id);
            ReagentList.Children.Add(card);
        }

        UpdateCardStates();
    }

    private void UpdateBatteryPercent()
    {
        var max = _batteryComp.MaxCharge;
        var batteryPercent = max > 0
            ? _batteryCharge * 100 / max
            : 0;

        // BW start
        BatteryBar.Level = batteryPercent / 100;
        BatteryStatusLabel.Value = Loc.GetString("bw-device-dispenser-charge", ("charge", $"{_batteryCharge:F0}"), ("max", $"{max:F0}"));
        BatteryStatusLabel.ValueColor = batteryPercent < 30 ? DevicePalettes.Rust : DevicePalettes.Phosphor;
        // BW end
    }

    private void BeakerChanged()
    {
        View.SetEntity(_beaker);

        var empty = _beaker == null;
        NoContainer.Visible = empty;
        ClearButton.Disabled = empty;
        EjectButton.Disabled = empty;
        ContainerReagents.Visible = !empty;
        // BW start: the next vessel may hold just as much
        _lastVolume = -1;
        _lastContentsHash = 0;
        _patterns.Clear();
        Scheme.Clear();
        // BW end
        if (_beaker is not { } beaker)
        {
            ContainerInfoName.Text = Loc.GetString("bw-device-dispenser-no-vessel"); // BW
            ContainerInfoFill.Text = string.Empty;
            ContainerReagents.RemoveAllChildren();
            return;
        }

        if (_ent.TryGetComponent<MetaDataComponent>(beaker, out var meta))
            ContainerInfoName.Text = meta.EntityName;
    }

    private void UpdateContents(EntityUid beaker)
    {
        if (!_solution.TryGetFitsInDispenser(beaker, out _, out var sol))
            return; // bug with the item slot whitelist if this happens

        OnChanged(ref _lastVolume, sol.Volume, () => VolumeChanged(sol));

        // BW start: the hash of a ValueList is new every time, and the list was rebuilt every frame
        var hash = new HashCode();
        hash.Add(sol.Contents.Count);
        foreach (var quantity in sol.Contents)
        {
            hash.Add(quantity.Reagent.Prototype);
            hash.Add(quantity.Quantity);
        }
        var contentsHash = hash.ToHashCode();
        // BW end
        OnChanged(ref _lastContentsHash, contentsHash, () => SolutionChanged(sol));
    }

    private void VolumeChanged(Solution sol)
    {
        ContainerInfoFill.Text = $"{sol.Volume} / {sol.MaxVolume}";
    }

    // BW start: a substance keeps its pattern while it is in the vessel
    private readonly Dictionary<string, int> _patterns = new();

    private void UpdatePatterns(Solution sol)
    {
        foreach (var gone in _patterns.Keys.Where(id => sol.Contents.All(q => q.Reagent.Prototype != id)).ToList())
        {
            _patterns.Remove(gone);
        }

        foreach (var quantity in sol.Contents)
        {
            if (_patterns.ContainsKey(quantity.Reagent.Prototype))
                continue;

            var free = 0;
            while (free < ScreenPattern.Count - 1 && _patterns.ContainsValue(free))
            {
                free++;
            }

            _patterns[quantity.Reagent.Prototype] = free;
        }
    }
    // BW end

    private void SolutionChanged(Solution sol)
    {
        // BW start
        UpdatePatterns(sol);
        var max = sol.MaxVolume.Float();
        Scheme.SetParts(sol.Contents.Select(q => (_patterns[q.Reagent.Prototype], max > 0 ? q.Quantity.Float() / max : 0)));
        // BW end
        ContainerReagents.RemoveAllChildren();
        foreach (var pair in sol.Contents)
        {
            var id = pair.Reagent.Prototype;
            var localizedName = _proto.Resolve(id, out var proto)
                ? proto.LocalizedName
                : $"??? {id} ???";

            // BW start: a table with the marks of the scheme
            var nameLabel = new Label { Text = localizedName, StyleClasses = { DeviceClass.ReadoutGreen }, HorizontalExpand = true, ClipText = true };
            var quantityLabel = new Label
            {
                Text = Loc.GetString("reagent-dispenser-window-quantity-label-text", ("quantity", pair.Quantity)),
                StyleClasses = { DeviceClass.ReadoutGreen },
            };
            // BW end

            ContainerReagents.Children.Add(new BoxContainer
            {
                Orientation = LayoutOrientation.Horizontal,
                SeparationOverride = 8, // BW
                Children =
                {
                    new ScreenSwatch { Pattern = _patterns[id] }, // BW
                    nameLabel,
                    quantityLabel
                }
            });
        }
    }

    delegate void Changed();

    private void OnChanged<T>(ref T cached, T value, Changed changed)
    where
        T: notnull, IEquatable<T>
    {
        if (cached.Equals(value))
            return;

        cached = value;
        changed();
    }

    private void OnChanged<T>(ref T? cached, T? value, Changed changed)
    where
        T: struct, IEquatable<T>
    {
        if (EqualityComparer<T?>.Default.Equals(cached, value))
            return;

        cached = value;
        changed();
    }

    private void Update()
    {
        OnChanged(ref _selectedAmount, _comp.DispenseAmount, () =>
        {
            AmountGrid.Selected = _selectedAmount.ToString();
            UpdateCardStates();
        });

        OnChanged(ref _beaker, _comp.Beaker, BeakerChanged);
        if (_beaker is { } beaker)
            UpdateContents(beaker);

        var oldCharge = _batteryCharge;
        _batteryCharge = _battery.GetCharge(_batteryEnt);

        // dont care if 1000J becomes 1000.1
        if ((int) oldCharge != (int) _batteryCharge)
        {
            UpdateBatteryPercent();
            UpdateCardStates();
        }
    }

    private void UpdateCardStates()
    {
        foreach (var child in ReagentList.Children)
        {
            if (child is not EnergyReagentCardControl card)
                continue;

            var totalCost = card.EnergyCost * _selectedAmount;
            card.SetAmount(_selectedAmount);
            card.SetDisabled(totalCost > _batteryCharge, Loc.GetString("bw-device-dispenser-no-energy"));
        }
    }
}
