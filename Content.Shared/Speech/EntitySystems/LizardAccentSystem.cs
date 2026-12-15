using System.Text.RegularExpressions;
using Content.Shared.Speech.Components;

namespace Content.Shared.Speech.EntitySystems;

public sealed partial class LizardAccentSystem : RelayAccentSystem<LizardAccentComponent>
{
    private static readonly Regex RegexLowerS = new("s+");
    private static readonly Regex RegexUpperS = new("S+");
    private static readonly Regex RegexInternalX = new(@"(\w)x");
    private static readonly Regex RegexLowerEndX = new(@"\bx([\-|r|R]|\b)");
    private static readonly Regex RegexUpperEndX = new(@"\bX([\-|r|R]|\b)");

    // ru-RU: hissing for cyrillic
    private static readonly Regex RegexLowerS_Ru = new("с+");
    private static readonly Regex RegexUpperS_Ru = new("С+");
    private static readonly Regex RegexLowerZ_Ru = new("з+");
    private static readonly Regex RegexUpperZ_Ru = new("З+");
    private static readonly Regex RegexLowerSh_Ru = new("ш+");
    private static readonly Regex RegexUpperSh_Ru = new("Ш+");
    private static readonly Regex RegexLowerCh_Ru = new("ч+");
    private static readonly Regex RegexUpperCh_Ru = new("Ч+");

    public override string Accentuate(string message, Entity<LizardAccentComponent>? ent = null)
    {
        // hissss
        message = RegexLowerS.Replace(message, "sss");
        // hiSSS
        message = RegexUpperS.Replace(message, "SSS");
        // ekssit
        message = RegexInternalX.Replace(message, "$1kss");
        // ecks
        message = RegexLowerEndX.Replace(message, "ecks$1");
        // eckS
        message = RegexUpperEndX.Replace(message, "ECKS$1");

        // ru-RU
        message = RegexLowerS_Ru.Replace(message, "ссс");
        message = RegexUpperS_Ru.Replace(message, "ССС");
        message = RegexLowerZ_Ru.Replace(message, "сс");
        message = RegexUpperZ_Ru.Replace(message, "СС");
        message = RegexLowerSh_Ru.Replace(message, "шшш");
        message = RegexUpperSh_Ru.Replace(message, "ШШШ");
        message = RegexLowerCh_Ru.Replace(message, "щщ");
        message = RegexUpperCh_Ru.Replace(message, "ЩЩ");

        return message;
    }
}
