// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Linq;
using Content.Shared.Preferences.Loadouts;
using Content.Shared.Roles;
using Content.Trauma.Common.Patrons;

namespace Content.Trauma.Shared.Maecenas;

/// <summary>
/// Personal (ckey-restricted) perks: loadout items, OOC icons and ghosts, plus ghosts unlocked by tiers or playtime.
/// </summary>
public static class MaecenasPersonal
{
    /// <summary>
    /// Saved personal ghost choice meaning the player picked the standard ghost.
    /// </summary>
    public const string DefaultGhost = "default";

    private const string LocalhostPrefix = "localhost@";

    public static bool MatchesCkey(IEnumerable<string> ckeys, string ckey)
    {
        if (ckey.StartsWith(LocalhostPrefix, StringComparison.OrdinalIgnoreCase))
            ckey = ckey[LocalhostPrefix.Length..];

        foreach (var test in ckeys)
        {
            if (string.Equals(test, ckey, StringComparison.OrdinalIgnoreCase))
                return true;
        }

        return false;
    }

    public static List<string> GetPersonalItems(IPrototypeManager prototypes, string ckey)
    {
        return GetPersonalLoadouts(prototypes, ckey)
            .SelectMany(loadout => GetLoadoutItems(prototypes, loadout))
            .Distinct()
            .Select(id => prototypes.TryIndex<EntityPrototype>(id, out var entity) ? entity.Name : id)
            .Distinct()
            .ToList();
    }

    private static IEnumerable<LoadoutPrototype> GetPersonalLoadouts(IPrototypeManager prototypes, string ckey)
    {
        return prototypes.EnumeratePrototypes<LoadoutPrototype>()
            .Where(loadout => loadout.Effects.OfType<CkeyRequirementLoadoutEffect>().Any(effect => MatchesCkey(effect.Ckey, ckey)));
    }

    public static List<OocIconPrototype> GetPersonalOocIcons(IPrototypeManager prototypes, string ckey)
    {
        return prototypes.EnumeratePrototypes<OocIconPrototype>()
            .Where(icon => MatchesCkey(icon.Ckey, ckey))
            .OrderBy(icon => icon.ID)
            .ToList();
    }

    public static List<PersonalGhostPrototype> GetPersonalGhosts(IPrototypeManager prototypes, string ckey)
    {
        return prototypes.EnumeratePrototypes<PersonalGhostPrototype>()
            .Where(ghost => MatchesCkey(ghost.Ckey, ckey))
            .OrderBy(ghost => ghost.ID)
            .ToList();
    }

    /// <summary>
    /// Ghosts the player can pick: their personal ghosts, then ones unlocked by their tiers, then public ones.
    /// </summary>
    /// <param name="requirementsMet">Checks a ghost's playtime requirements, ghosts with requirements are unavailable without it.</param>
    public static List<PersonalGhostPrototype> GetAvailableGhosts(
        IPrototypeManager prototypes,
        string ckey,
        IReadOnlyCollection<ProtoId<PatronTierPrototype>> tiers,
        Func<PersonalGhostPrototype, bool>? requirementsMet)
    {
        bool Allowed(PersonalGhostPrototype ghost)
        {
            return ghost.Requirements is not { Count: > 0 } || requirementsMet?.Invoke(ghost) == true;
        }

        var personal = GetPersonalGhosts(prototypes, ckey).Where(Allowed);

        var tierGhosts = prototypes.EnumeratePrototypes<PersonalGhostPrototype>()
            .Where(ghost => !MatchesCkey(ghost.Ckey, ckey) && ghost.Tiers.Any(tiers.Contains) && Allowed(ghost))
            .OrderBy(ghost => ghost.ID);

        var publicGhosts = prototypes.EnumeratePrototypes<PersonalGhostPrototype>()
            .Where(ghost => ghost.IsPublic && Allowed(ghost))
            .OrderBy(ghost => ghost.ID);

        return personal.Concat(tierGhosts).Concat(publicGhosts).ToList();
    }

    /// <summary>
    /// The ghost to show for a player: the saved choice if they can still use it,
    /// none if they chose the standard ghost, otherwise their first personal ghost (other ghosts are never a default).
    /// </summary>
    public static PersonalGhostPrototype? ResolveGhost(
        IPrototypeManager prototypes,
        string ckey,
        IReadOnlyCollection<ProtoId<PatronTierPrototype>> tiers,
        string? selection,
        Func<PersonalGhostPrototype, bool>? requirementsMet)
    {
        if (selection == DefaultGhost)
            return null;

        var available = GetAvailableGhosts(prototypes, ckey, tiers, requirementsMet);
        if (selection != null && available.FirstOrDefault(ghost => ghost.ID == selection) is { } chosen)
            return chosen;

        return available.FirstOrDefault(ghost => MatchesCkey(ghost.Ckey, ckey));
    }

    public static bool HasPersonalPerks(IPrototypeManager prototypes, string ckey)
    {
        return GetPersonalLoadouts(prototypes, ckey).Any()
               || prototypes.EnumeratePrototypes<OocIconPrototype>().Any(icon => MatchesCkey(icon.Ckey, ckey))
               || prototypes.EnumeratePrototypes<PersonalGhostPrototype>().Any(ghost => MatchesCkey(ghost.Ckey, ckey));
    }

    /// <summary>
    /// One localized line per kind of personal perk the ckey has, without markup.
    /// </summary>
    public static List<string> GetPersonalLines(IPrototypeManager prototypes, string ckey)
    {
        var lines = new List<string>();

        var items = GetPersonalItems(prototypes, ckey);
        if (items.Count > 0)
            lines.Add(Loc.GetString("maecenas-personal-items", ("items", string.Join(", ", items))));

        var icons = GetPersonalOocIcons(prototypes, ckey);
        if (icons.Count > 0)
            lines.Add(Loc.GetString("maecenas-personal-ooc-icons", ("icons", string.Join(", ", icons.Select(icon => Loc.GetString(icon.Name))))));

        var ghosts = GetPersonalGhosts(prototypes, ckey);
        if (ghosts.Count > 0)
            lines.Add(Loc.GetString("maecenas-personal-ghosts", ("ghosts", string.Join(", ", ghosts.Select(ghost => Loc.GetString(ghost.Name))))));

        return lines;
    }

    private static IEnumerable<string> GetLoadoutItems(IPrototypeManager prototypes, LoadoutPrototype loadout)
    {
        var sources = new List<IEquipmentLoadout> { loadout };
        if (loadout.StartingGear is { } gearId && prototypes.TryIndex(gearId, out var gear))
            sources.Add(gear);

        foreach (var source in sources)
        {
            foreach (var item in source.Equipment.Values)
                yield return item.Id;
            foreach (var item in source.Storage.Values.SelectMany(items => items))
                yield return item.Id;
            foreach (var item in source.Inhand)
                yield return item.Id;
        }
    }
}
