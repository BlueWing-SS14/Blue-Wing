using System.Diagnostics.CodeAnalysis;
using Content.Shared.Roles;
using Content.Shared.Roles.Jobs;
using Robust.Shared.Prototypes;

namespace Content.Shared._BW.Economy;

public sealed partial class SalarySystem : EntitySystem
{
    [Dependency] private SharedJobSystem _jobs = default!;

    public int GetSalary(ProtoId<JobPrototype> job)
    {
        if (!TryGetDepartmentSalary(job, out var salary))
            return 0;

        var rank = salary.Ranks.GetValueOrDefault(job, salary.DefaultRank);
        return salary.Base + ProtoMan.Index(rank).Bonus;
    }

    public bool TryGetDepartmentSalary(ProtoId<JobPrototype> job, [NotNullWhen(true)] out DepartmentSalaryPrototype? salary)
    {
        salary = null;

        if (!_jobs.TryGetPrimaryDepartment(job, out var department) && !_jobs.TryGetDepartment(job, out department))
            return false;

        foreach (var proto in ProtoMan.EnumeratePrototypes<DepartmentSalaryPrototype>())
        {
            if (proto.Department != department.ID)
                continue;

            salary = proto;
            return true;
        }

        return false;
    }
}
