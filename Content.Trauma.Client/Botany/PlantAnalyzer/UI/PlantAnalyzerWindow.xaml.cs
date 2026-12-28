// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.UserInterface.Controls;
using Content.Shared.Atmos;
using Content.Shared.Atmos.EntitySystems;
using Content.Shared.Botany.Components;
using Content.Shared.Botany.Items.Components;
using Content.Shared.Botany.Systems;
using Content.Shared.Random;
using Content.Trauma.Shared.Botany.PlantAnalyzer;
using Robust.Shared.Timing;
using System.Text;

namespace Content.Trauma.Client.Botany.PlantAnalyzer.UI;

[GenerateTypedNameReferences]
public sealed partial class PlantAnalyzerWindow : FancyWindow
{
    [Dependency] private IEntityManager _ent = default!;
    [Dependency] private IPrototypeManager _proto = default!;
    private BotanySystem _botany = default!;
    private SharedAtmosphereSystem _atmos = default!;

    public event Action<PlantAnalyzerModes>? OnSetMode;
    public event Action<int>? OnSelectGene;
    public event Action<int>? OnSelectEntry;
    public event Action? OnDeleteEntry;

    private PlantAnalyzerComponent _comp = default!;
    private EntityUid? _plant;
    private EntProtoId? _seed;
    private int _geneCount = -1;
    private int _consumeCount = -1;
    private int _exudeCount = -1;
    private int _chemicalCount = -1;
    private bool _updating;
    private EntityUid? _growing;
    private int _stageCount;

    public PlantAnalyzerWindow()
    {
        IoCManager.InjectDependencies(this);
        RobustXamlLoader.Load(this);

        _botany = _ent.System<BotanySystem>();
        _atmos = _ent.System<SharedAtmosphereSystem>();

        Tabs.OnTabChanged += _ =>
        {
            OnSetMode?.Invoke((PlantAnalyzerModes) Tabs.CurrentTab);
        };

        // offset individual lists index to shitty per-databank index
        GeneDatabaseList.OnItemSelected += args => SelectEntry(args.ItemIndex, 0);
        ConsumeDatabaseList.OnItemSelected += args => SelectEntry(args.ItemIndex, _geneCount);
        ExudeDatabaseList.OnItemSelected += args => SelectEntry(args.ItemIndex, _geneCount + _consumeCount);
        ChemicalDatabaseList.OnItemSelected += args => SelectEntry(args.ItemIndex, _geneCount + _consumeCount + _exudeCount);

        DeleteDatabaseEntryButton.OnPressed += _ => OnDeleteEntry?.Invoke();
    }

    private void SelectEntry(int i, int offset)
    {
        if (!_updating)
            OnSelectEntry?.Invoke(i + offset);
    }

    public void SetOwner(EntityUid uid)
    {
        _comp = _ent.GetComponent<PlantAnalyzerComponent>(uid);
        Tabs.CurrentTab = (int) _comp.Mode;

        GeneList.Clear();
        foreach (var entry in SeedData.AllGenes)
        {
            GeneList.AddItem(GeneName(entry.Name));
        }
        GeneList[_comp.GeneIndex].Selected = true;
        GeneList.OnItemSelected += args => OnSelectGene?.Invoke(args.ItemIndex);

        Update();
    }

    protected override void FrameUpdate(FrameEventArgs args)
    {
        base.FrameUpdate(args);

        Update();
        if (StagesBox.Visible)
            UpdateStage();
    }

    private void ShowStages(EntityUid? uid, EntProtoId? seed, int count)
    {
        // A living plant has a look of its own, a seed has what is going to grow out of it.
        RSI? rsi = null;
        if (uid is { } plant)
            rsi = _ent.GetComponentOrNull<SpriteComponent>(plant)?.BaseRSI;
        else if (seed is { } id && _proto.Index(id).TryGetComponent<SpriteComponent>(out var sprite, _ent.ComponentFactory))
            rsi = sprite.BaseRSI;

        _growing = uid != null && _ent.HasComponent<PlantHolderComponent>(uid) ? uid : null;
        _stageCount = count;
        StagesBox.Visible = Stages.SetPlant(rsi, count);
        UpdateStage();
    }

    /// <summary>The plant grows while the window is open.</summary>
    private void UpdateStage()
    {
        if (_growing is not { } plant || !_ent.TryGetComponent<PlantHolderComponent>(plant, out var holder))
        {
            Stages.Current = 0;
            StageLabel.Text = Loc.GetString("bw-device-plant-stages-ref", ("max", _stageCount));
            return;
        }

        var dead = _ent.System<PlantHolderSystem>().IsDead(plant);
        Stages.Current = dead ? 0 : _ent.System<PlantSystem>().GetGrowthStageValue(plant);
        StageLabel.Text = dead ? Loc.GetString("bw-device-plant-dead")
            : holder.ReadyForHarvest ? Loc.GetString("bw-device-plant-ripe")
            : Loc.GetString("bw-device-plant-stages-now", ("stage", Stages.Current), ("max", _stageCount));
    }

    private void Update()
    {
        _updating = true;
        if (_comp.GeneBank.Count != _geneCount)
        {
            _geneCount = _comp.GeneBank.Count;
            UpdateGenes();
        }
        if (_comp.ConsumeGasesBank.Count != _consumeCount)
        {
            _consumeCount = _comp.ConsumeGasesBank.Count;
            UpdateGases(ConsumeDatabaseList, _comp.ConsumeGasesBank, 0);
        }
        if (_comp.ExudeGasesBank.Count != _exudeCount)
        {
            _exudeCount = _comp.ExudeGasesBank.Count;
            UpdateGases(ExudeDatabaseList, _comp.ExudeGasesBank, _consumeCount);
        }
        if (_comp.ChemicalBank.Count != _chemicalCount)
        {
            _chemicalCount = _comp.ChemicalBank.Count;
            UpdateChemicals();
        }

        if (_comp.Plant != _plant || _comp.Seed != _seed)
        {
            _plant = _comp.Plant;
            _seed = _comp.Seed;
            Populate(_plant, _seed);
        }
        _updating = false;
    }

    private void UpdateGenes()
    {
        GeneDatabaseList.Clear();
        foreach (var gene in _comp.GeneBank)
        {
            var entry = SeedData.AllGenes[gene.GeneID];
            var mutationValue = entry.Type switch
            {
                SeedDataType.Float => $"{gene.GeneValue:F2}",
                SeedDataType.Int => $"{(int) gene.GeneValue:D0}",
                SeedDataType.HarvestType => Loc.GetString($"plant-analyzer-harvest-{((HarvestType) gene.GeneValue).ToString()}"),
                SeedDataType.Bool => Loc.GetString(gene.GeneValue == 0f ? "bw-window-plant-no" : "bw-window-plant-yes"),
                _ => Loc.GetString("bw-window-na")
            };
            GeneDatabaseList.AddItem($"{GeneName(entry.Name)}: {mutationValue}");
        }

        if (_comp.DatabankIndex < _geneCount)
            GeneDatabaseList[_comp.DatabankIndex].Selected = true;
    }

    private void UpdateGases(ItemList list, List<GasData> databank, int offset)
    {
        list.Clear();
        foreach (var gene in databank)
        {
            list.AddItem($"{GasName(gene.GasID)}: {gene.GasValue}");
        }

        var len = databank.Count;
        var index = _comp.DatabankIndex - (_geneCount + offset);
        if (index >= 0 && index < len)
            list[index].Selected = true;
    }

    private void UpdateChemicals()
    {
        ChemicalDatabaseList.Clear();
        foreach (var gene in _comp.ChemicalBank)
        {
            var data = gene.ChemValue;
            var foreign = data.Inherent ? "" : Loc.GetString("bw-window-plant-foreign");
            ChemicalDatabaseList.AddItem(Loc.GetString("bw-window-plant-gene", ("name", _proto.Index<Content.Shared.Chemistry.Reagent.ReagentPrototype>(gene.ChemID).LocalizedName), ("foreign", foreign), ("min", data.Min), ("max", data.Max), ("divisor", data.PotencyDivisor)));
        }

        var index = _comp.DatabankIndex - (_geneCount + _consumeCount + _exudeCount);
        if (index >= 0 && index < _chemicalCount)
            ChemicalDatabaseList[index].Selected = true;
    }

    public void Populate(EntityUid? uid, EntProtoId? seed)
    {
        NoData.Visible = uid == null && seed == null;
        PlantName.Visible = !NoData.Visible;
        ScanData.Visible = !NoData.Visible;
        MutationData.Visible = !NoData.Visible;
        if (NoData.Visible)
            return;

        if (!_botany.TryGetPlantComponent<PlantComponent>(uid, seed, out var plant) ||
            !_botany.TryGetPlantComponent<PlantDataComponent>(uid, seed, out var data))
            return;

        // Process message fields into strings.
        StringBuilder chemString = new();
        if (_botany.TryGetPlantComponent<PlantChemicalsComponent>(uid, seed, out var chems))
        {
            foreach (var chem in chems.Chemicals.Keys)
            {
                Separate(chemString);
                chemString.Append(_proto.Index(chem).LocalizedName);
            }
        }

        StringBuilder exudeGases = new();
        StringBuilder consumeGases = new();
        if (_botany.TryGetPlantComponent<PlantConsumeExudeGasComponent>(uid, seed, out var gases))
        {
            foreach (var gas in gases.ExudeGasses.Keys)
            {
                Separate(exudeGases);
                exudeGases.Append(GasName(gas));
            }

            foreach (var gas in gases.ConsumeGasses.Keys)
            {
                Separate(consumeGases);
                consumeGases.Append(GasName(gas));
            }
        }

        _botany.TryGetPlantComponent<PlantAtmosphericComponent>(uid, seed, out var atmos);
        _botany.TryGetPlantComponent<PlantGrowthComponent>(uid, seed, out var growth);
        _botany.TryGetPlantComponent<PlantHarvestComponent>(uid, seed, out var harvest);
        _botany.TryGetPlantComponent<PlantToxinsComponent>(uid, seed, out var toxins);
        _botany.TryGetPlantComponent<PlantWeedPestComponent>(uid, seed, out var weeds);

        PlantName.Text = seed is { } id
            ? Loc.GetString("bw-window-plant-seed", ("value", $"{_proto.Index(id).Name}"))
            : Loc.GetString("bw-window-plant-plant", ("value", $"{Name(uid)}"));

        ShowStages(uid, seed, plant.GrowthStages);

        // Basics
        PlantYield.Value = $"{plant.Yield}";
        Potency.Value = $"{plant.Potency:F0}%";
        var harvestType = harvest?.HarvestRepeat is { } repeat
            ? Loc.GetString($"plant-analyzer-harvest-{repeat}")
            : Loc.GetString("bw-window-na");
        Repeat.Value = harvestType;
        Endurance.Value = $"{plant.Endurance:F0}";
        Chemicals.SetMessage(chemString.Length == 0 ? Loc.GetString("bw-window-none") : chemString.ToString());
        var exudeText = exudeGases.Length == 0 ? Loc.GetString("bw-window-none") : exudeGases.ToString();
        ExudeGases.SetMessage(exudeText);
        var consumeText = consumeGases.Length == 0 ? Loc.GetString("bw-window-none") : consumeGases.ToString();
        ConsumeGases.SetMessage(consumeText);
        Lifespan.Value = $"{plant.Lifespan:F1}";
        Maturation.Value = $"{plant.Maturation:F1}";
        Production.Value = $"{plant.Production:F1}";
        GrowthStages.Value = $"{plant.GrowthStages}";
        // Tolerances
        NutrientUsage.Value = $"{growth?.NutrientConsumption ?? 0f:F2}";
        WaterUsage.Value = $"{growth?.WaterConsumption ?? 0f:F2}";
        ToxinsTolerance.Value = $"{toxins?.ToxinsTolerance:F1}";
        ToxinUptakeDivisor.Value = $"{toxins?.ToxinUptakeDivisor:F1}";
        LowHeatTolerance.Value = Loc.GetString("bw-window-plant-kelvin", ("value", $"{atmos?.LowHeatTolerance:F1}"));
        HighHeatTolerance.Value = Loc.GetString("bw-window-plant-kelvin", ("value", $"{atmos?.HighHeatTolerance:F1}"));
        LowPressureTolerance.Value = Loc.GetString("bw-window-plant-kpa", ("value", $"{atmos?.LowPressureTolerance}"));
        HighPressureTolerance.Value = Loc.GetString("bw-window-plant-kpa", ("value", $"{atmos?.HighPressureTolerance}"));
        PestTolerance.Value = $"{weeds?.PestTolerance:F1}";
        WeedTolerance.Value = $"{weeds?.WeedTolerance:F1}";

        // Misc
        StringBuilder mutations = new();
        if (_comp.ScannedMutations.Count == 0)
        {
            mutations.Append(Loc.GetString("bw-window-none"));
        }
        else
        {
            foreach (var mutation in _comp.ScannedMutations)
            {
                Separate(mutations);
                mutations.Append(mutation);
            }
        }

        Traits.SetMessage(mutations.ToString());

        StringBuilder speciation = new();
        if (data.MutationPrototypes.Count == 0)
        {
            speciation.Append(Loc.GetString("bw-window-none"));
        }
        else
        {
            foreach (var mutation in data.MutationPrototypes)
            {
                Separate(speciation);
                speciation.Append(_proto.Index(mutation).Name);
            }
        }

        PlantMutations.SetMessage(speciation.ToString());
    }

    // A list reads as one line that wraps.
    private static void Separate(StringBuilder text)
    {
        if (text.Length != 0)
            text.Append(", ");
    }

    private string GeneName(string gene)
        => Loc.GetString($"bw-window-plant-trait-{gene.Replace(" ", string.Empty)}");

    private new string Name(EntityUid? uid)
        => _ent.GetComponentOrNull<MetaDataComponent>(uid)?.EntityName ?? string.Empty;

    private string GasName(Gas gas)
        => Loc.GetString(_atmos.GetGas(gas).Name);
}
