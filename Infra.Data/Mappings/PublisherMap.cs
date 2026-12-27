using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infra.Data.Mappings;

public sealed class PublisherMap : IEntityTypeConfiguration<Publisher>
{
    public void Configure(EntityTypeBuilder<Publisher> builder)
    {
        builder.ToTable(nameof(Publisher));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).IsRequired();
        builder.Property(x => x.Cnpj).IsRequired(false);
        builder.Property(x => x.SourceId).IsRequired(false);
        builder.Property(x => x.Source).HasConversion<EnumNameConverter<SourceEnum>>().IsRequired();
    }
}
