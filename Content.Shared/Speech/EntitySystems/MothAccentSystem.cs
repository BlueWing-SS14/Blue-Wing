using System.Text.RegularExpressions;
using Content.Shared.Speech.Components;

namespace Content.Shared.Speech.EntitySystems;

public sealed partial class MothAccentSystem : RelayAccentSystem<MothAccentComponent>
{
    private static readonly Regex RegexLowerBuzz = new("z{1,3}");
    private static readonly Regex RegexUpperBuzz = new("Z{1,3}");

    // ru-RU: buzzing for cyrillic
    private static readonly Regex RegexLowerBuzzRu = new("[жз]{1,3}");
    private static readonly Regex RegexUpperBuzzRu = new("[ЖЗ]{1,3}");

    public override string Accentuate(string message, Entity<MothAccentComponent>? ent = null)
    {
        // buzzz
        message = RegexLowerBuzz.Replace(message, "zzz");
        // buZZZ
        message = RegexUpperBuzz.Replace(message, "ZZZ");
        message = RegexLowerBuzzRu.Replace(message, m => new string(m.Value[0], 3));
        message = RegexUpperBuzzRu.Replace(message, m => new string(m.Value[0], 3));

        return message;
    }
}
