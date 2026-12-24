using System.Threading.Tasks;
using Robust.Shared.Network;

namespace Content.Server.Database;

public enum GulagCreditStatus : byte
{
    /// <summary>
    /// No pending credit changed the ban, e.g. because it is no longer active.
    /// </summary>
    NothingApplied,
    Applied,

    /// <summary>
    /// Something else edited the ban at the same time. Nothing was written and the credits are still pending.
    /// </summary>
    Conflict,
}

public readonly record struct GulagCreditResult(GulagCreditStatus Status, DateTimeOffset? Expiration = null);

public sealed partial class ServerDbManager
{
    public Task<bool> AddGulagCredit(Guid id, int banId, NetUserId userId, double seconds)
    {
        DbWriteOpsMetric.Inc();
        return RunDbCommand(() => _db.AddGulagCredit(id, banId, userId, seconds));
    }

    public Task<List<int>> GetBansWithPendingGulagCredits()
    {
        DbReadOpsMetric.Inc();
        return RunDbCommand(() => _db.GetBansWithPendingGulagCredits());
    }

    public Task<GulagCreditResult> ApplyGulagCredits(int banId, bool allowSharedBans)
    {
        DbWriteOpsMetric.Inc();
        return RunDbCommand(() => _db.ApplyGulagCredits(banId, allowSharedBans));
    }
}
