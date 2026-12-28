using System.Linq;
using System.Threading.Tasks;
using Content.Shared.Bed.Cryostorage;
using Content.Shared.Database;
using Content.Shared.GameTicking;
using Content.Shared.Mind;
using Content.Shared.Mobs.Systems;
using Content.Shared.Roles;
using Content.Shared.Silicons.Borgs.Components;
using Content.Shared.Silicons.StationAi;
using Robust.Shared.Network;
using Robust.Shared.Prototypes;

namespace Content.Server._BW.Economy;

public sealed partial class BankSystem
{
    [Dependency] private MobStateSystem _mobState = default!;

    private static readonly ProtoId<DepartmentPrototype> SiliconDepartment = "Silicon";

    public int GetSalary(EntityUid mindId)
    {
        return _jobs.MindTryGetJobId(mindId, out var job) && job is { } id
            ? _salary.GetSalary(id)
            : 0;
    }

    private double GetWorkedShare(BankAccountComponent account)
    {
        var duration = _ticker.RoundDuration();
        return duration > TimeSpan.Zero
            ? Math.Clamp((duration - account.JoinedAt) / duration, 0, 1)
            : 1;
    }

    private void OnRunLevelChanged(GameRunLevelChangedEvent ev)
    {
        if (ev is not { Old: GameRunLevel.InRound, New: GameRunLevel.PostRound })
            return;

        var salaries = new List<SalaryPayment>();
        var query = EntityQueryEnumerator<BankAccountComponent, MindComponent>();
        while (query.MoveNext(out var uid, out var account, out var mind))
        {
            var share = GetWorkedShare(account);
            var salary = (int) Math.Round(GetSalary(uid) * share);
            if (salary > 0 && IsAlive(uid, mind))
                salaries.Add(new SalaryPayment((uid, account), account.UserId, salary, share));
        }

        if (salaries.Count > 0)
            Track(PaySalaries(_ticker.RoundId, salaries));
    }

    private bool IsAlive(EntityUid mindId, MindComponent mind)
    {
        if (mind.OwnedEntity is not { } body ||
            TerminatingOrDeleted(body) ||
            HasComp<CryostorageContainedComponent>(body))
        {
            return false;
        }

        if (_jobs.MindIsInDepartment(mindId, SiliconDepartment))
        {
            return (HasComp<BorgChassisComponent>(body) || HasComp<StationAiHeldComponent>(body)) &&
                   !_mobState.IsDead(body);
        }

        return !_mind.IsCharacterDeadIc(mind);
    }

    private async Task PaySalaries(int roundId, List<SalaryPayment> payments)
    {
        foreach (var payment in payments.Where(p => p.Account.Comp.AccountId == null))
        {
            await RefreshAccount(payment.Account);
        }

        var salaries = new Dictionary<int, int>();
        foreach (var payment in payments)
        {
            if (payment.Account.Comp.AccountId is { } id)
                salaries.TryAdd(id, payment.Amount);
            else
                Log.Error($"Could not pay a salary to {payment.UserId}, the bank account is not loaded.");
        }

        var balances = await _db.PayBankSalaries(roundId, salaries);

        foreach (var payment in payments)
        {
            var account = payment.Account;
            if (account.Comp.AccountId is not { } id || !balances.Remove(id, out var balance))
                continue;

            var amount = salaries[id];
            account.Comp.Balance = balance;
            SendAccountInfo(account);

            _adminLog.Add(LogType.Economy,
                LogImpact.Low,
                $"Paid a salary of {amount} to bank account {id} of {payment.UserId}, balance: {balance}");

            if (_player.TryGetSessionById(payment.UserId, out var session))
            {
                _chat.DispatchServerMessage(session,
                    Loc.GetString("bank-salary-received",
                        ("amount", amount),
                        ("balance", balance),
                        ("share", (int) Math.Round(payment.Share * 100))));
            }
        }
    }

    private readonly record struct SalaryPayment(Entity<BankAccountComponent> Account, NetUserId UserId, int Amount, double Share);
}
