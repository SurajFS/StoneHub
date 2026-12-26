using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Moderation.Domain;

namespace Moderation.Infrastructure.Persistence;

public sealed class UserBlockConfiguration : IEntityTypeConfiguration<UserBlock>
{
    public void Configure(EntityTypeBuilder<UserBlock> builder)
    {
        builder.ToTable("UserBlocks");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.BlockedName).IsRequired().HasMaxLength(200);

        builder.HasIndex(x => new { x.BlockerId, x.BlockedId }).IsUnique();
        builder.HasIndex(x => x.BlockedId);
    }
}
