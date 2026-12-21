using LiveLearn.Assessment.Infrastructure.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LiveLearn.Assessment.Infrastructure.EntityConfigurations.Read;


internal sealed class LockedTaskReadConfiguration : IEntityTypeConfiguration<LockedTask>
{
    public void Configure(EntityTypeBuilder<LockedTask> builder)
    {
        builder.ToTable("locked_tasks");

        builder.HasKey(e => new { e.TaskId, e.CourseId });
    }
}
