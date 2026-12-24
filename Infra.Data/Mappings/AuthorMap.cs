using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infra.Data.Mappings;

public sealed class AuthorMap : IEntityTypeConfiguration<Author>
{
    public void Configure(EntityTypeBuilder<Author> builder)
    {
        builder.ToTable(nameof(Author));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Name).IsRequired();
        builder.Property(x => x.Biography).IsRequired(false);
        builder.Property(x => x.SourceId).IsRequired(false);
        builder.Property(x => x.Source).HasConversion<SourceEnumConverter>().IsRequired();
        builder.Property(x => x.CreatedAt).HasColumnType("date");
    }
}
