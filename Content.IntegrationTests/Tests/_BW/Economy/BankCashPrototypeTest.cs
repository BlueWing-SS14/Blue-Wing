using System.IO;
using System.Linq;
using System.Text.RegularExpressions;
using Content.IntegrationTests.Fixtures;
using Content.Server.Cargo.Systems;
using Content.Shared._BW.Economy;
using Content.Shared.Stacks;
using Robust.Shared.ContentPack;
using Robust.Shared.GameObjects;
using Robust.Shared.Prototypes;
using Robust.Shared.Utility;

namespace Content.IntegrationTests.Tests._BW.Economy;

[TestFixture]
public sealed class BankCashPrototypeTest : GameTest
{
    private static readonly ResPath Prototypes = new("/Prototypes");
    private static readonly ResPath EconomyPrototypes = new("/Prototypes/_BW/Economy");

    private static readonly string[] ForbiddenComponents =
    [
        "Cash",
        "Currency",
        "Material",
        "PhysicalComposition",
        "StackPrice",
    ];

    [Test]
    public async Task CashHasNoUseOutsideTheBank()
    {
        await Server.WaitAssertion(() =>
        {
            var pricing = Server.System<PricingSystem>();
            var cash = GetCashPrototypes();
            Assert.That(cash, Is.Not.Empty);

            Assert.Multiple(() =>
            {
                foreach (var prototype in cash)
                {
                    Assert.That(prototype.HideSpawnMenu, Is.True, $"{prototype.ID} can be picked by random gifts");
                    Assert.That(prototype.Components.ContainsKey("BankCash"), Is.True, $"{prototype.ID} can be cloned");
                    Assert.That(pricing.GetEstimatedPrice(prototype), Is.Zero, $"{prototype.ID} can be sold");

                    foreach (var component in ForbiddenComponents)
                    {
                        Assert.That(prototype.Components.ContainsKey(component), Is.False, $"{prototype.ID} has {component}");
                    }
                }

                foreach (var stack in SProtoMan.EnumeratePrototypes<StackPrototype>())
                {
                    Assert.That(cash.Any(prototype => prototype.ID == stack.Spawn.Id),
                        Is.EqualTo(stack.ID == BankCurrency.Stack.Id),
                        $"Stack {stack.ID} spawns {stack.Spawn}");
                }
            });
        });
    }

    [Test]
    public async Task CashIsNotReferencedByOtherPrototypes()
    {
        await Server.WaitAssertion(() =>
        {
            var resources = Server.ResolveDependency<IResourceManager>();
            var names = GetCashPrototypes().Select(prototype => prototype.ID).Append(BankCurrency.Stack.Id).Distinct();
            var pattern = new Regex($@"\b(?:{string.Join('|', names.Select(Regex.Escape))})\b");
            var files = resources.ContentFindFiles(Prototypes).Where(path => path.Extension == "yml").ToArray();
            Assert.That(files.Any(path => path.TryRelativeTo(EconomyPrototypes, out _)), Is.True);

            Assert.Multiple(() =>
            {
                foreach (var path in files)
                {
                    if (path.TryRelativeTo(EconomyPrototypes, out _))
                        continue;

                    using var reader = new StreamReader(resources.ContentFileRead(path));
                    Assert.That(pattern.IsMatch(reader.ReadToEnd()), Is.False, $"{path} mentions bank cash");
                }
            });
        });
    }

    private EntityPrototype[] GetCashPrototypes()
    {
        return SProtoMan.EnumeratePrototypes<EntityPrototype>()
            .Where(prototype => !prototype.Abstract &&
                                prototype.TryComp<StackComponent>(out var stack, SEntMan.ComponentFactory) &&
                                stack.StackTypeId == BankCurrency.Stack)
            .ToArray();
    }
}
