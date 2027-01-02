// SPDX-License-Identifier: AGPL-3.0-or-later

using Robust.Shared.ContentPack;
using Robust.Shared.Utility;

namespace Content.Client._BW.Guidebook;

/// <summary>
///     Translated pages mirror the layout of /ServerInfo under /ServerInfo/_BW/(culture).
/// </summary>
public static class TranslatedPages
{
    private static readonly ResPath Root = new("/ServerInfo");

    /// <summary>
    ///     Returns the page in the language of the interface, or the original if it isn't translated.
    /// </summary>
    public static ResPath Translate(IResourceManager res, ResPath path)
    {
        var culture = IoCManager.Resolve<ILocalizationManager>().DefaultCulture;
        if (culture == null || !path.TryRelativeTo(Root, out var relative))
            return path;

        var translated = Root / "_BW" / culture.Name / relative.Value;
        return res.ContentFileExists(translated) ? translated : path;
    }
}
