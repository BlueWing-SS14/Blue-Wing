using Content.Server.GameTicking.Rules;
using Content.Server.NukeOps;
using Content.Shared.GameTicking.Components;
using Content.Shared.GameTicking.Rules.Components;
using Content.Shared.NukeOps;

namespace Content.Server._BW.Economy;

public sealed partial class BankSystem
{
    private void InitializeWar()
    {
        SubscribeLocalEvent<WarDeclaredEvent>(OnWarDeclared, after: [typeof(ServerNukeopsRuleSystem)]);
    }

    private void OnWarDeclared(ref WarDeclaredEvent ev)
    {
        if (ev.Status != WarConditionStatus.WarReady)
            return;

        var query = EntityQueryEnumerator<BankAccountComponent>();
        while (query.MoveNext(out var uid, out var account))
        {
            SendAccountInfo((uid, account));
        }
    }

    private bool IsWar()
    {
        var query = EntityQueryEnumerator<NukeopsRuleComponent, ActiveGameRuleComponent>();
        while (query.MoveNext(out var rule, out _))
        {
            if (rule.WarDeclaredTime != null)
                return true;
        }

        return false;
    }
}
