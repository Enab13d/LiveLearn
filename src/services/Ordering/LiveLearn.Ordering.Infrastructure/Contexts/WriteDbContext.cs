using AppAny.Quartz.EntityFrameworkCore.Migrations;
using AppAny.Quartz.EntityFrameworkCore.Migrations.PostgreSQL;
using LiveLearn.Ordering.Domain.Entities;
using LiveLearn.Ordering.Infrastructure.Models;
using LiveLearn.Ordering.Infrastructure.Sagas;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace LiveLearn.Ordering.Infrastructure.Contexts;


public sealed class WriteDbContext(DbContextOptions<WriteDbContext> options) : DbContext(options)
{
    public DbSet<CourseProjection> CourseProjections { get; set; } = null!;
    public DbSet<EnrollmentProjection> EnrollmentProjections { get; set; } = null!;
    public DbSet<Order> Orders { get; set; } = null!;
    public DbSet<PurchaseSagaState> PurchaseSagaStates { get; set; } = null!;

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
