using LiveLearn.Identity.Domain.Entities;
using MassTransit;
using Microsoft.EntityFrameworkCore;

namespace LiveLearn.Identity.Infrastructure.Context;

public sealed class IdentityDbContext(DbContextOptions<IdentityDbContext> options) : DbContext(options)
{
    public DbSet<User> Users { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(IdentityDbContext).Assembly);
        modelBuilder.AddTransactionalOutboxEntities();
        base.OnModelCreating(modelBuilder);
    }
}
