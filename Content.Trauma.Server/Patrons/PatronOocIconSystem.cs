// SPDX-License-Identifier: AGPL-3.0-or-later

using Content.Trauma.Common.Patrons;
using Content.Trauma.Server.LinkAccount;

namespace Content.Trauma.Server.Patrons;

/// <summary>
/// Saves the OOC icon a player picked, <see cref="LinkAccountManager.SetOocIcon"/> checks they can use it.
/// </summary>
public sealed partial class PatronOocIconSystem : EntitySystem
{
    [Dependency] private LinkAccountManager _linkAccount = default!;

    public override void Initialize()
    {
        SubscribeNetworkEvent<ChangePatronOocIconEvent>(OnChangeIcon);
    }

    private void OnChangeIcon(ChangePatronOocIconEvent ev, EntitySessionEventArgs args)
    {
        _linkAccount.SetOocIcon(args.SenderSession.UserId, ev.Icon?.Id);
    }
}
