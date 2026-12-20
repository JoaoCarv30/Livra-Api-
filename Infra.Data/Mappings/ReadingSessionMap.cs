using Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infra.Data.Mappings;

public sealed class ReadingSessionMap : IEntityTypeConfiguration<ReadingSession>
{
    public void Configure(EntityTypeBuilder<ReadingSession> builder)
    {
        builder.ToTable(nameof(ReadingSession));
        builder.HasKey(x => x.Id);

        builder.HasOne(x => x.UserBook)
            .WithMany(x => x.ReadingSessions)
            .HasForeignKey(x => x.UserBookId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
