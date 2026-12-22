using LiveLearn.Certificate.Infrastructure.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace LiveLearn.Certificate.Infrastructure.EntityConfigurations.Read;

internal sealed class CertificateReadModelConfiguration : IEntityTypeConfiguration<CertificateReadModel>
{
    public void Configure(EntityTypeBuilder<CertificateReadModel> builder)
    {
        builder.ToTable("certificates");
        builder.HasKey(e => e.Id);
    }
}
