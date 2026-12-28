// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Text;
using System.Text.RegularExpressions;
using Robust.Shared.Localization;

namespace Content.Trauma.Common.Localizations;

/// <summary>
///     Mappers write names of places on beacons and faxes by hand, in English and each in their own way. This looks them up
///     in the locale, so that maps do not have to be edited. A name that is not there stays as it is.
/// </summary>
public static class PlaceNames
{
    private const string Prefix = "bw-place-";
    private static readonly Regex Separator = new("[^a-z0-9]+", RegexOptions.Compiled);

    public static string Localize(string name)
    {
        return Loc.TryGetString(Prefix + GetKey(name), out var localized) ? localized : name;
    }

    /// <summary>
    ///     "CMO's Office", "cmo office" and "CMO office fax" are all "cmo-office".
    /// </summary>
    public static string GetKey(string name)
    {
        var text = name.ToLowerInvariant().Replace("'s", string.Empty).Replace("'", string.Empty);
        var key = new StringBuilder();
        foreach (var word in Separator.Split(text))
        {
            if (word is "" or "fax")
                continue;

            if (key.Length > 0)
                key.Append('-');
            key.Append(word);
        }

        return key.ToString();
    }
}
