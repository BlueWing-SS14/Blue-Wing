// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Shared.Materials;

namespace Content.Server.Power.Generator;

public sealed partial class GeneratorSystem
{
    /// <summary>
    ///     How much fuel fits into a generator, in the same units as <see cref="GetFuel"/>. Zero when there is no limit.
    /// </summary>
    public float GetFuelCapacity(EntityUid uid)
    {
        if (TryComp<SolidFuelGeneratorAdapterComponent>(uid, out var solid))
            return (CompOrNull<MaterialStorageComponent>(uid)?.StorageLimit ?? 0) * solid.Multiplier;

        if (TryComp<ChemicalFuelGeneratorAdapterComponent>(uid, out var chemical)
            && chemical.Reagents.Count > 0
            && _solutionContainer.ResolveSolution(uid, chemical.SolutionName, ref chemical.Solution, out var solution))
            return solution.MaxVolume.Float() * chemical.Reagents.Values.Max();

        return 0;
    }
}
