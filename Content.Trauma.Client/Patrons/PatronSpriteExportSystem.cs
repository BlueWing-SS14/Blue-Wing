// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Client.Administration.Managers;
using Content.Client.Sprite;
using Content.Shared.Verbs;
using Content.Trauma.Client.LinkAccount;
using Robust.Shared.Exceptions;

namespace Content.Trauma.Client.Patrons;

/// <summary>
/// Lets patrons with ghost cosmetics export any entity's sprite, like admins can from the debug verbs.
/// </summary>
public sealed partial class PatronSpriteExportSystem : EntitySystem
{
    [Dependency] private IClientAdminManager _admin = default!;
    [Dependency] private ContentSpriteSystem _contentSprite = default!;
    [Dependency] private LinkAccountManager _linkAccount = default!;
    [Dependency] private IRuntimeLog _runtimeLog = default!;

    public static readonly VerbCategory PatronActions = new("verb-categories-patron-actions", null);

    public override void Initialize()
    {
        SubscribeLocalEvent<GetVerbsEvent<Verb>>(GetVerbs);
    }

    private void GetVerbs(GetVerbsEvent<Verb> ev)
    {
        // Admins already have it under debug.
        if (_admin.IsAdmin() || _linkAccount.Tier is not { GhostCosmetics: true })
            return;

        var target = ev.Target;
        ev.Verbs.Add(new Verb
        {
            Text = Loc.GetString("export-entity-verb-get-data-text"),
            Category = PatronActions,
            Act = async () =>
            {
                try
                {
                    await _contentSprite.Export(target);
                }
                catch (Exception e)
                {
                    _runtimeLog.LogException(e, $"{nameof(PatronSpriteExportSystem)}.{nameof(GetVerbs)}");
                }
            },
        });
    }
}
