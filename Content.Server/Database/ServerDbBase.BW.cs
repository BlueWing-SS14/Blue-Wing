using System.Linq;
using System.Threading.Tasks;
using Content.Shared.Database;
using Microsoft.EntityFrameworkCore;
using Robust.Shared.Network;

namespace Content.Server.Database;

public abstract partial class ServerDbBase
{
    private static readonly TimeSpan MaxGulagReduction = TimeSpan.FromDays(3650);

    public async Task<bool> AddGulagCredit(Guid id, int banId, NetUserId userId, double seconds)
    {
        await using var db = await GetDb();

        // An earlier attempt may have been committed even though the caller saw an error.
        if (await db.DbContext.GulagCredit.AnyAsync(c => c.Id == id))
            return true;

        if (!await db.DbContext.Ban.AnyAsync(b => b.Id == banId))
            return false;

        db.DbContext.GulagCredit.Add(new GulagCredit
        {
            Id = id,
            BanId = banId,
            UserId = userId.UserId,
            Seconds = seconds,
            CreatedAt = DateTime.UtcNow,
        });

        await db.DbContext.SaveChangesAsync();
        return true;
    }

    public async Task<List<int>> GetBansWithPendingGulagCredits()
    {
        await using var db = await GetDb();

        return await db.DbContext.GulagCredit
            .Where(c => c.ProcessedAt == null)
            .Select(c => c.BanId)
            .Distinct()
            .ToListAsync();
    }

    public async Task<GulagCreditResult> ApplyGulagCredits(int banId, bool allowSharedBans)
    {
        await using var db = await GetDb();
        await using var tx = await db.DbContext.Database.BeginTransactionAsync();

        var credits = await db.DbContext.GulagCredit
            .AsNoTracking()
            .Where(c => c.BanId == banId && c.ProcessedAt == null)
            .ToListAsync();

        if (credits.Count == 0)
            return new GulagCreditResult(GulagCreditStatus.NothingApplied);

        var ban = await db.DbContext.Ban
            .AsNoTracking()
            .Include(b => b.Players)
            .Include(b => b.Unban)
            .SingleAsync(b => b.Id == banId);

        var now = DateTime.UtcNow;
        DateTime? newExpiration = null;

        if (ban.Type == BanType.Server &&
            ban.Unban == null &&
            ban.ExpirationTime is { } storedExpiration &&
            NormalizeDatabaseTime(storedExpiration) is var expiration &&
            expiration > now)
        {
            // IP and HWID matches confine a player but don't entitle them to change the ban.
            var players = ban.Players!;
            var seconds = credits
                .Where(c => players.Any(p => p.UserId == c.UserId) && (allowSharedBans || players.Count == 1))
                .Sum(c => c.Seconds);

            var reduction = GulagReductionFromSeconds(seconds);
            if (reduction > TimeSpan.Zero)
            {
                newExpiration = expiration - now > reduction ? expiration - reduction : now;

                var updated = await db.DbContext.Ban
                    .Where(b => b.Id == banId &&
                                !db.DbContext.Unban.Any(u => u.BanId == b.Id) &&
                                b.ExpirationTime == expiration)
                    .ExecuteUpdateAsync(setters => setters
                        .SetProperty(b => b.ExpirationTime, newExpiration)
                        .SetProperty(b => b.LastEditedById, (Guid?) null)
                        .SetProperty(b => b.LastEditedAt, now));

                if (updated == 0)
                    return new GulagCreditResult(GulagCreditStatus.Conflict);
            }
        }

        var ids = credits.Select(c => c.Id).ToList();
        var processed = await db.DbContext.GulagCredit
            .Where(c => ids.Contains(c.Id) && c.ProcessedAt == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(c => c.ProcessedAt, now));

        // Another server got to some of them first, disposing the transaction rolls the expiration back.
        if (processed != ids.Count)
            return new GulagCreditResult(GulagCreditStatus.Conflict);

        await tx.CommitAsync();

        return newExpiration is { } applied
            ? new GulagCreditResult(GulagCreditStatus.Applied, new DateTimeOffset(applied))
            : new GulagCreditResult(GulagCreditStatus.NothingApplied);
    }

    private static TimeSpan GulagReductionFromSeconds(double seconds)
    {
        if (!double.IsFinite(seconds) || seconds <= 0)
            return TimeSpan.Zero;

        // Postgres timestamps only have microsecond precision.
        var microseconds = Math.Round(Math.Min(seconds, MaxGulagReduction.TotalSeconds) * 1_000_000d);
        return TimeSpan.FromTicks((long) microseconds * TimeSpan.TicksPerMicrosecond);
    }
}
