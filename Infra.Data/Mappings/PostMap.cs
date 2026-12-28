using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infra.Data.Mappings;

public sealed class PostMap : IEntityTypeConfiguration<Post>
{
    public void Configure(EntityTypeBuilder<Post> builder)
    {
        builder.ToTable(nameof(Post));
        builder.HasKey(x => x.Id);
        builder.HasIndex(x => new { x.CreatedAt, x.Id });
        builder.Property(x => x.Rating).HasPrecision(2, 1);
        builder.HasMany(x => x.LikedBy).WithMany().UsingEntity("PostLikes",
            right => right.HasOne(typeof(User)).WithMany().HasForeignKey("UserId"),
            left => left.HasOne(typeof(Post)).WithMany().HasForeignKey("PostId"));
        builder.Property(x => x.Content).IsRequired();
        builder.Property(x => x.Type).HasConversion<EnumNameConverter<PostType>>().IsRequired();

        builder.HasOne(x => x.User)
            .WithMany(x => x.Posts)
            .HasForeignKey(x => x.UserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(x => x.Book)
            .WithMany(x => x.Posts)
            .HasForeignKey(x => x.BookId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
