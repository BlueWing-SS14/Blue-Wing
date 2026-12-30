using Content.Server.Administration.Managers;
using Content.Server.EUI;
using Content.Shared.Administration;
using Content.Shared.Database;
using Content.Shared.Verbs;
using Robust.Shared.Player;
using Robust.Shared.Utility;

namespace Content.Server._BW.NanoParty;

public sealed partial class NanoPartyVerbSystem : EntitySystem
{
    [Dependency] private EuiManager _eui = default!;
    [Dependency] private IAdminManager _admin = default!;

    public override void Initialize()
    {
        base.Initialize();
        SubscribeLocalEvent<ActorComponent, GetVerbsEvent<Verb>>(OnVerbs);
    }

    private void OnVerbs(Entity<ActorComponent> ent, ref GetVerbsEvent<Verb> args)
    {
        if (!TryComp<ActorComponent>(args.User, out var user) || !_admin.HasAdminFlag(user.PlayerSession, AdminFlags.Admin))
            return;

        var admin = user.PlayerSession;
        var chosen = ent.Comp.PlayerSession.UserId;
        args.Verbs.Add(new Verb
        {
            Text = Loc.GetString("nanoparty-verb"),
            Message = Loc.GetString("nanoparty-verb-description"),
            Category = VerbCategory.Admin,
            Icon = new SpriteSpecifier.Rsi(new ResPath("/Textures/_BW/NanoParty/saw.rsi"), "icon"),
            Act = () => _eui.OpenEui(new NanoPartyControlEui(chosen), admin),
            Impact = LogImpact.Low,
        });
    }
}
