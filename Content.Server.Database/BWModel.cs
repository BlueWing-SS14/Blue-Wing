using System;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace Content.Server.Database;

internal static class BWModel
{
    public static void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<GulagCredit>()
            .Property(c => c.Id)
            .ValueGeneratedNever();

        modelBuilder.Entity<GulagCredit>()
            .HasIndex(c => c.ProcessedAt);

        modelBuilder.Entity<BankAccount>()
            .HasIndex(a => a.ProfileId)
            .IsUnique();
    }
}

/// <summary>
/// Sentence reduction earned in the gulag. The ID is made by the game server so that retries can't credit it twice.
/// </summary>
public sealed class GulagCredit
{
    public Guid Id { get; set; }

    [ForeignKey(nameof(Ban))]
    public int BanId { get; set; }

    public Ban? Ban { get; set; }

    /// <summary>
    /// The player who earned the credit.
    /// </summary>
    public Guid UserId { get; set; }

    public double Seconds { get; set; }

    public DateTime CreatedAt { get; set; }

    /// <summary>
    /// When the credit was applied or rejected, null while it is still pending.
    /// </summary>
    public DateTime? ProcessedAt { get; set; }
}

public sealed class BankAccount
{
    public int Id { get; set; }

    [ForeignKey(nameof(Profile))]
    public int ProfileId { get; set; }

    public Profile? Profile { get; set; }

    public int Balance { get; set; }

    public int? LastSalaryRound { get; set; }
}
