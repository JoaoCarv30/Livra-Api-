using Domain.Entities;
using Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Infra.Data.Mappings;

public sealed class FriendshipMap : IEntityTypeConfiguration<Friendship>
{
    public void Configure(EntityTypeBuilder<Friendship> builder)
    {
        builder.ToTable("Friendships", table =>
        {
            table.HasCheckConstraint("CK_Friendships_DistinctUsers", """
                "RequesterId" <> "ReceiverId"
                """);
            table.HasCheckConstraint("CK_Friendships_Status", """
                ("Status" = 'Accepted' AND "AcceptedAt" IS NOT NULL) OR
                ("Status" IN ('Pending', 'Declined') AND "AcceptedAt" IS NULL)
                """);
        });
        builder.Property(f => f.Status).HasConversion<EnumNameConverter<FriendshipStatus>>()
            .IsConcurrencyToken();
        builder.Property(f => f.UpdatedAt).IsConcurrencyToken();
        builder.HasOne(f => f.Requester).WithMany(u => u.SentFriendships).HasForeignKey(f => f.RequesterId);
        builder.HasOne(f => f.Receiver).WithMany(u => u.ReceivedFriendships).HasForeignKey(f => f.ReceiverId);
        builder.HasIndex(f => new { f.RequesterId, f.Status });
        builder.HasIndex(f => new { f.ReceiverId, f.Status });
    }
}
