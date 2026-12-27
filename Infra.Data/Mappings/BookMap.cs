using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infra.Data.Mappings;

public sealed class BookMap : IEntityTypeConfiguration<Book>
{
    public void Configure(EntityTypeBuilder<Book> builder)
    {
        builder.ToTable(nameof(Book));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.AverageRating).HasPrecision(3, 2);
        builder.Property(x => x.Title).IsRequired();
        builder.Property(x => x.Subtitle).IsRequired(false);
        builder.Property(x => x.Description).IsRequired(false);
        builder.Property(x => x.Isbn10).IsRequired(false);
        builder.Property(x => x.Isbn13).IsRequired(false);
        builder.Property(x => x.CoverImageObjectKey).IsRequired(false);
        builder.Property(x => x.CoverImageSourceUrl).IsRequired(false);
        builder.Property(x => x.PublishedDate).HasColumnType("date");
        builder.Property(x => x.Language).IsRequired(false);
        builder.Property(x => x.SourceId).IsRequired(false);
        builder.Property(x => x.Source).HasConversion<EnumNameConverter<SourceEnum>>().IsRequired();

        builder.HasOne(x => x.Author)
            .WithMany(x => x.Books)
            .HasForeignKey(x => x.AuthorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Publisher)
            .WithMany(x => x.Books)
            .HasForeignKey(x => x.PublisherId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
