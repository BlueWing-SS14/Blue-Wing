using System.Linq;
using System.Threading.Tasks;
using Content.Shared._BW.Economy;
using Microsoft.EntityFrameworkCore;
using Robust.Shared.Network;

namespace Content.Server.Database;

public abstract partial class ServerDbBase
{
    private const int SalaryAttempts = 5;

    public async Task<BankAccountRecord?> GetOrCreateBankAccount(NetUserId userId, int slot)
    {
        await using var db = await GetDb();

        var profileId = await db.DbContext.Profile
            .Where(p => p.Preference.UserId == userId.UserId && p.Slot == slot)
            .Select(p => (int?) p.Id)
            .SingleOrDefaultAsync();

        if (profileId is not { } id)
            return null;

        if (await FindBankAccountByProfile(db.DbContext, id) is { } existing)
            return existing;

        var account = new BankAccount { ProfileId = id };
        db.DbContext.BankAccount.Add(account);

        try
        {
            await db.DbContext.SaveChangesAsync();
        }
        catch (DbUpdateException)
        {
            db.DbContext.ChangeTracker.Clear();
            return await FindBankAccountByProfile(db.DbContext, id);
        }

        return new BankAccountRecord(account.Id, account.Balance);
    }

    public async Task<BankAccountRecord?> GetBankAccount(int accountId)
    {
        await using var db = await GetDb();

        return await FindBankAccount(db.DbContext, accountId);
    }

    public async Task<NetUserId?> GetBankAccountOwner(int accountId)
    {
        await using var db = await GetDb();

        var owner = await db.DbContext.BankAccount
            .Where(a => a.Id == accountId)
            .Select(a => (Guid?) a.Profile!.Preference.UserId)
            .SingleOrDefaultAsync();

        return owner is { } userId ? new NetUserId(userId) : null;
    }

    public async Task<Dictionary<int, int>> GetCharacterBankBalances(NetUserId userId)
    {
        await using var db = await GetDb();

        return await db.DbContext.BankAccount
            .Where(a => a.Profile!.Preference.UserId == userId.UserId)
            .Select(a => new { a.Profile!.Slot, a.Balance })
            .ToDictionaryAsync(a => a.Slot, a => a.Balance);
    }

    public async Task<int?> DepositToBankAccount(int accountId, int amount)
    {
        if (!BankLimits.IsValidAmount(amount))
            return null;

        await using var db = await GetDb();
        await using var tx = await db.DbContext.Database.BeginTransactionAsync();

        if (!await CreditBankAccount(db.DbContext, accountId, amount))
            return null;

        var balance = await GetBankBalance(db.DbContext, accountId);
        await tx.CommitAsync();
        return balance;
    }

    public async Task<int?> WithdrawFromBankAccount(int accountId, int amount)
    {
        if (!BankLimits.IsValidAmount(amount))
            return null;

        await using var db = await GetDb();
        await using var tx = await db.DbContext.Database.BeginTransactionAsync();

        if (!await DebitBankAccount(db.DbContext, accountId, amount))
            return null;

        var balance = await GetBankBalance(db.DbContext, accountId);
        await tx.CommitAsync();
        return balance;
    }

    public async Task<BankTransferResult> TransferBankBalance(int sourceId, int targetId, int amount, int fee)
    {
        if (!BankLimits.IsValidAmount(amount) || fee < 0 || !BankLimits.IsValidAmount(amount + fee) || sourceId == targetId)
            return new BankTransferResult(BankTransferStatus.InvalidRequest);

        await using var db = await GetDb();
        await using var tx = await db.DbContext.Database.BeginTransactionAsync();

        bool debited;
        bool credited;
        if (sourceId < targetId)
        {
            debited = await DebitBankAccount(db.DbContext, sourceId, amount + fee);
            credited = debited && await CreditBankAccount(db.DbContext, targetId, amount);
        }
        else
        {
            credited = await CreditBankAccount(db.DbContext, targetId, amount);
            debited = credited && await DebitBankAccount(db.DbContext, sourceId, amount + fee);
        }

        if (!debited || !credited)
        {
            await tx.RollbackAsync();

            var source = await FindBankAccount(db.DbContext, sourceId);
            var status = source is { } record && record.Balance >= amount + fee
                ? BankTransferStatus.TargetUnavailable
                : BankTransferStatus.InsufficientFunds;

            return new BankTransferResult(status, source?.Balance ?? 0);
        }

        var sourceBalance = await GetBankBalance(db.DbContext, sourceId);
        var targetBalance = await GetBankBalance(db.DbContext, targetId);
        await tx.CommitAsync();

        return new BankTransferResult(BankTransferStatus.Success, sourceBalance, targetBalance);
    }

    public async Task<Dictionary<int, BankSalaryResult>> PayBankSalaries(
        int roundId,
        IReadOnlyDictionary<int, int> salaries,
        Func<int, int, int>? getTax)
    {
        var results = new Dictionary<int, BankSalaryResult>();

        await using var db = await GetDb();
        await using var tx = await db.DbContext.Database.BeginTransactionAsync();

        foreach (var (accountId, salary) in salaries.OrderBy(s => s.Key))
        {
            if (!BankLimits.IsValidAmount(salary))
                continue;

            for (var attempt = 0; attempt < SalaryAttempts; attempt++)
            {
                var unpaid = db.DbContext.BankAccount
                    .Where(a => a.Id == accountId && (a.LastSalaryRound == null || a.LastSalaryRound != roundId));

                if (await unpaid.Select(a => (int?) a.Balance).SingleOrDefaultAsync() is not { } current)
                    break;

                var tax = Math.Clamp(getTax?.Invoke(current, salary) ?? 0, 0, salary);
                var balance = current + salary - tax;
                if (balance > BankLimits.MaxBalance)
                    break;

                var updated = await unpaid
                    .Where(a => a.Balance == current)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(a => a.Balance, balance)
                        .SetProperty(a => a.LastSalaryRound, roundId));

                if (updated != 1)
                    continue;

                results[accountId] = new BankSalaryResult(balance, tax);
                break;
            }
        }

        await tx.CommitAsync();
        return results;
    }

    private static async Task<bool> CreditBankAccount(ServerDbContext db, int accountId, int amount)
    {
        return await db.BankAccount
            .Where(a => a.Id == accountId && a.Balance <= BankLimits.MaxBalance - amount)
            .ExecuteUpdateAsync(setters => setters.SetProperty(a => a.Balance, a => a.Balance + amount)) == 1;
    }

    private static async Task<bool> DebitBankAccount(ServerDbContext db, int accountId, int amount)
    {
        return await db.BankAccount
            .Where(a => a.Id == accountId && a.Balance >= amount)
            .ExecuteUpdateAsync(setters => setters.SetProperty(a => a.Balance, a => a.Balance - amount)) == 1;
    }

    private static Task<int> GetBankBalance(ServerDbContext db, int accountId)
    {
        return db.BankAccount
            .Where(a => a.Id == accountId)
            .Select(a => a.Balance)
            .SingleAsync();
    }

    private static async Task<BankAccountRecord?> FindBankAccount(ServerDbContext db, int accountId)
    {
        return await db.BankAccount
            .Where(a => a.Id == accountId)
            .Select(a => (BankAccountRecord?) new BankAccountRecord(a.Id, a.Balance))
            .SingleOrDefaultAsync();
    }

    private static async Task<BankAccountRecord?> FindBankAccountByProfile(ServerDbContext db, int profileId)
    {
        return await db.BankAccount
            .Where(a => a.ProfileId == profileId)
            .Select(a => (BankAccountRecord?) new BankAccountRecord(a.Id, a.Balance))
            .SingleOrDefaultAsync();
    }
}
