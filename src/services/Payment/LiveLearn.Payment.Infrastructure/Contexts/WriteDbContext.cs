using AppAny.Quartz.EntityFrameworkCore.Migrations;
using AppAny.Quartz.EntityFrameworkCore.Migrations.PostgreSQL;
using LiveLearn.Payment.Domain.Entities;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace LiveLearn.Payment.Infrastructure.Contexts;


public sealed class WriteDbContext(DbContextOptions<WriteDbContext> options) : DbContext(options)
{
    public DbSet<OrderPayment> OrderPayments { get; set; } = null!;

    public DbSet<Earning> Earnings { get; set; } = null!;

    public DbSet<JournalEntry> JournalEntries { get; set; } = null!;

    public DbSet<PayoutAccount> PayoutAccounts { get; set; } = null!;

    public DbSet<PayoutRun> PayoutRuns { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.ApplyConfigurationsFromAssembly(typeof(WriteDbContext).Assembly,
            a => a.AssemblyQualifiedName?.Contains("EntityConfigurations.Write") == true);

        modelBuilder.AddTransactionalOutboxEntities();

        // Quartz's job store tables (C2). Must match TablePrefix in the Quartz store configuration.
        modelBuilder.AddQuartz(q => q.UsePostgreSql(prefix: "qrtz_", schema: "quartz"));
    }
}
