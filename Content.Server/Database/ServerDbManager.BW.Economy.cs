using System.Threading.Tasks;
using Robust.Shared.Network;

namespace Content.Server.Database;

public enum BankTransferStatus : byte
{
    Success,
    InvalidRequest,
    InsufficientFunds,
    TargetUnavailable,
}

public readonly record struct BankAccountRecord(int Id, int Balance);

public readonly record struct BankTransferResult(BankTransferStatus Status, int SourceBalance = 0, int TargetBalance = 0);

public sealed partial class ServerDbManager
{
    public Task<BankAccountRecord?> GetOrCreateBankAccount(NetUserId userId, int slot)
    {
        DbWriteOpsMetric.Inc();
        return RunDbCommand(() => _db.GetOrCreateBankAccount(userId, slot));
    }

    public Task<BankAccountRecord?> GetBankAccount(int accountId)
    {
        DbReadOpsMetric.Inc();
        return RunDbCommand(() => _db.GetBankAccount(accountId));
    }

    public Task<NetUserId?> GetBankAccountOwner(int accountId)
    {
        DbReadOpsMetric.Inc();
        return RunDbCommand(() => _db.GetBankAccountOwner(accountId));
    }

    public Task<Dictionary<int, int>> GetCharacterBankBalances(NetUserId userId)
    {
        DbReadOpsMetric.Inc();
        return RunDbCommand(() => _db.GetCharacterBankBalances(userId));
    }

    public Task<int?> DepositToBankAccount(int accountId, int amount)
    {
        DbWriteOpsMetric.Inc();
        return RunDbCommand(() => _db.DepositToBankAccount(accountId, amount));
    }

    public Task<int?> WithdrawFromBankAccount(int accountId, int amount)
    {
        DbWriteOpsMetric.Inc();
        return RunDbCommand(() => _db.WithdrawFromBankAccount(accountId, amount));
    }

    public Task<BankTransferResult> TransferBankBalance(int sourceId, int targetId, int amount)
    {
        DbWriteOpsMetric.Inc();
        return RunDbCommand(() => _db.TransferBankBalance(sourceId, targetId, amount));
    }

    public Task<Dictionary<int, int>> PayBankSalaries(int roundId, IReadOnlyDictionary<int, int> salaries)
    {
        DbWriteOpsMetric.Inc();
        return RunDbCommand(() => _db.PayBankSalaries(roundId, salaries));
    }
}
