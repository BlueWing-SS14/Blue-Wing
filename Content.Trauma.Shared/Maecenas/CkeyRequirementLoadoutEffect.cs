// SPDX-License-Identifier: AGPL-3.0-or-later

using System.Diagnostics.CodeAnalysis;
using Content.Shared.Preferences;
using Content.Shared.Preferences.Loadouts;
using Content.Shared.Preferences.Loadouts.Effects;
using Robust.Shared.Player;

namespace Content.Trauma.Shared.Maecenas;

/// <summary>
/// Only allows a loadout for the given ckeys.
/// </summary>
public sealed partial class CkeyRequirementLoadoutEffect : LoadoutEffect
{
    [DataField(required: true)]
    public List<string> Ckey = new();

    public override bool Validate(HumanoidCharacterProfile profile, RoleLoadout loadout, ICommonSession? session, IDependencyCollection collection, [NotNullWhen(false)] out FormattedMessage? reason)
    {
        if (session != null && MaecenasPersonal.MatchesCkey(Ckey, session.Name))
        {
            reason = null;
            return true;
        }

        reason = FormattedMessage.FromUnformatted(Loc.GetString("loadout-group-player-restriction"));
        return false;
    }
}
