using System.Linq;
using System.Threading.Tasks;
using Content.Shared.Afk.Events;
using Content.Shared.Bed.Cryostorage;
using Content.Shared.CCVar;
using Content.Shared.Database;
using Content.Shared.GameTicking;
using Content.Shared.Mind;
using Content.Shared.Mobs.Systems;
using Content.Shared.Roles;
using Content.Shared.Silicons.Borgs.Components;
using Content.Shared.Silicons.StationAi;
using Robust.Shared.Enums;
using Robust.Shared.Network;
using Robust.Shared.Player;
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

    private void InitializeAttendance()
    {
        _player.PlayerStatusChanged += OnSessionStatus;
        SubscribeLocalEvent<AfkEvent>((ref AfkEvent ev) => SetInactive(ev.Session.UserId, true));
        SubscribeLocalEvent<UnAfkEvent>((ref UnAfkEvent ev) => SetInactive(ev.Session.UserId, false));
    }

    private void OnSessionStatus(object? sender, SessionStatusEventArgs ev)
    {
        if (ev.NewStatus is SessionStatus.Disconnected or SessionStatus.InGame)
            SetInactive(ev.Session.UserId, ev.NewStatus == SessionStatus.Disconnected);
    }

    private void SetInactive(NetUserId user, bool inactive)
    {
        if (_ticker.RunLevel != GameRunLevel.InRound)
            return;

        var now = _ticker.RoundDuration();
        var query = EntityQueryEnumerator<BankAccountComponent>();
        while (query.MoveNext(out _, out var account))
        {
            if (account.UserId != user)
                continue;

            if (inactive)
                account.InactiveSince ??= now;
            else if (account.InactiveSince is { } start)
            {
                account.InactiveTime += now - start;
                account.InactiveSince = null;
            }
        }
    }

    private double GetWorkedShare(BankAccountComponent account)
    {
        var duration = _ticker.RoundDuration();
        var worked = (account.InactiveSince ?? duration) - account.JoinedAt - account.InactiveTime;
        // Restarting short rounds must not be the best way to earn.
        var shift = Math.Max(duration.TotalMinutes, _cfg.GetCVar(BWCVars.BankFullShift));
        return shift > 0
            ? Math.Clamp(worked.TotalMinutes / shift, 0, 1)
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
            var advance = Math.Min(GetAdvance(account), salary);
            if (salary > advance && IsAlive(uid, mind))
                salaries.Add(new SalaryPayment((uid, account), account.UserId, salary, advance, share));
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
        // Snapshot before Track adds this payout. A failed operation is logged by Track
        // and must not prevent everyone else from being paid.
        await Task.WhenAll(_pending).ConfigureAwait(ConfigureAwaitOptions.SuppressThrowing | ConfigureAwaitOptions.ContinueOnCapturedContext);

        foreach (var payment in payments.Where(p => p.Account.Comp.AccountId == null))
        {
            await RefreshAccount(payment.Account);
        }

        var salaries = new Dictionary<int, int>();
        foreach (var payment in payments)
        {
            if (payment.Account.Comp.AccountId is { } id)
                salaries.TryAdd(id, payment.Amount - payment.Advance);
            else
                Log.Error($"Could not pay a salary to {payment.UserId}, the bank account is not loaded.");
        }

        var results = await _db.PayBankSalaries(roundId, salaries, Tariff.GetTax);

        foreach (var payment in payments)
        {
            var account = payment.Account;
            if (account.Comp.AccountId is not { } id || !results.Remove(id, out var result))
                continue;

            account.Comp.Revision++;
            account.Comp.Balance = result.Balance;
            SendAccountInfo(account);

            _adminLog.Add(LogType.Economy,
                LogImpact.Low,
                $"Paid a salary of {payment.Amount} to bank account {id} of {payment.UserId}, advance: {payment.Advance}, tax: {result.Tax}, balance: {result.Balance}");

            if (_player.TryGetSessionById(payment.UserId, out var session))
                SendPayslip(session, payment, result);
        }
    }

    private readonly record struct SalaryPayment(Entity<BankAccountComponent> Account, NetUserId UserId, int Amount, int Advance, double Share);
}
