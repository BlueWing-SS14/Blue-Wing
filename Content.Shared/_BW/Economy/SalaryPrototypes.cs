using Content.Shared.Roles;
using Robust.Shared.Prototypes;

namespace Content.Shared._BW.Economy;

[Prototype]
public sealed partial class SalaryRankPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public int Bonus;
}

[Prototype]
public sealed partial class DepartmentSalaryPrototype : IPrototype
{
    [IdDataField]
    public string ID { get; private set; } = default!;

    [DataField(required: true)]
    public ProtoId<DepartmentPrototype> Department;

    [DataField(required: true)]
    public int Base;

    [DataField(required: true)]
    public ProtoId<SalaryRankPrototype> DefaultRank;

    [DataField]
    public Dictionary<ProtoId<JobPrototype>, ProtoId<SalaryRankPrototype>> Ranks = new();
}
