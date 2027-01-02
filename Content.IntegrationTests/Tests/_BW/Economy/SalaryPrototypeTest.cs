using System.Linq;
using Content.IntegrationTests.Fixtures;
using Content.Shared._BW.Economy;
using Content.Shared.CartridgeLoader;
using Content.Shared.PDA;
using Content.Shared.Roles;
using Robust.Shared.GameObjects;
using Robust.Shared.Map;
using Robust.Shared.Prototypes;

namespace Content.IntegrationTests.Tests._BW.Economy;

[TestFixture]
public sealed class SalaryPrototypeTest : GameTest
{
    [Test]
    public async Task EveryDepartmentHasSalaries()
    {
        await Server.WaitAssertion(() =>
        {
            var salaries = SProtoMan.EnumeratePrototypes<DepartmentSalaryPrototype>().ToArray();
            var system = Server.System<SalarySystem>();

            Assert.Multiple(() =>
            {
                foreach (var department in SProtoMan.EnumeratePrototypes<DepartmentPrototype>())
                {
                    if (Pair.IsTestPrototype(department))
                        continue;

                    Assert.That(salaries.Count(s => s.Department == department.ID), Is.EqualTo(1), $"{department.ID} needs exactly one salary prototype");

                    foreach (var job in department.Roles)
                    {
                        Assert.That(BankLimits.IsValidAmount(system.GetSalary(job)), Is.True, $"{job} has no salary");
                    }
                }

                foreach (var salary in salaries)
                {
                    foreach (var job in salary.Ranks.Keys)
                    {
                        Assert.That(system.TryGetDepartmentSalary(job, out var used), Is.True);
                        Assert.That(used, Is.EqualTo(salary), $"{job} is not paid by {salary.ID}");
                    }
                }
            });
        });
    }

    [Test]
    public async Task SalaryDependsOnDepartmentAndRank()
    {
        await Server.WaitAssertion(() =>
        {
            var system = Server.System<SalarySystem>();
            Assert.Multiple(() =>
            {
                Assert.That(system.GetSalary("SecurityCadet"), Is.EqualTo(400));
                Assert.That(system.GetSalary("SecurityOfficer"), Is.EqualTo(450));
                Assert.That(system.GetSalary("Warden"), Is.EqualTo(550));
                Assert.That(system.GetSalary("HeadOfSecurity"), Is.EqualTo(950));
                Assert.That(system.GetSalary("ChiefEngineer"), Is.EqualTo(850));
                Assert.That(system.GetSalary("ChiefMedicalOfficer"), Is.EqualTo(850));
                Assert.That(system.GetSalary("ResearchDirector"), Is.EqualTo(850));
                Assert.That(system.GetSalary("Quartermaster"), Is.EqualTo(770));
                Assert.That(system.GetSalary("HeadOfPersonnel"), Is.EqualTo(710));
                Assert.That(system.GetSalary("Captain"), Is.EqualTo(1300));
                Assert.That(system.GetSalary("Passenger"), Is.EqualTo(130));
            });
        });
    }

    [Test]
    public async Task CrewPdasHaveBankProgram()
    {
        await Server.WaitAssertion(() =>
        {
            var loader = Server.System<CartridgeLoaderSystem>();
            Assert.Multiple(() =>
            {
                foreach (var job in SProtoMan.EnumeratePrototypes<JobPrototype>())
                {
                    if (!job.SetPreference ||
                        !SProtoMan.TryIndex(job.StartingGear, out var gear) ||
                        !gear.Equipment.TryGetValue("id", out var id) ||
                        !SProtoMan.Index(id).HasComp<PdaComponent>(SEntMan.ComponentFactory))
                    {
                        continue;
                    }

                    var pda = SEntMan.Spawn(id, MapCoordinates.Nullspace);
                    var programs = loader.GetAllPrograms(pda).Count(p => SEntMan.HasComponent<BankCartridgeComponent>(p));
                    Assert.That(programs, Is.EqualTo(1), $"{id} of {job.ID}");
                    SEntMan.DeleteEntity(pda);
                }
            });
        });
    }
}
