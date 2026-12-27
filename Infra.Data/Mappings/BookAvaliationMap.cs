using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infra.Data.Mappings;

public sealed class BookAvaliationMap : IEntityTypeConfiguration<BookAvaliation>
{
    public void Configure(EntityTypeBuilder<BookAvaliation> builder)
    {
        builder.ToTable("BookAvaliations", table =>
            table.HasCheckConstraint("CK_BookAvaliations_Rating", """
                "Rating" BETWEEN 0 AND 5
                """));
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.BookId, x.UserId }).IsUnique();

        builder.HasOne(x => x.Book)
            .WithMany(x => x.Avaliations)
            .HasForeignKey(x => x.BookId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(x => x.User)
            .WithMany()
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
