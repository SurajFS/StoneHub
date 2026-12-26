using Microsoft.EntityFrameworkCore;
using Moderation.Domain;
using Moderation.Infrastructure.Persistence;

namespace Moderation.Infrastructure;

public sealed class ModerationDbContext(DbContextOptions<ModerationDbContext> options) : DbContext(options)
{
    public DbSet<UserBlock> UserBlocks => Set<UserBlock>();
    public DbSet<Report> Reports => Set<Report>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.HasDefaultSchema("moderation");
        builder.ApplyConfiguration(new UserBlockConfiguration());
        builder.ApplyConfiguration(new ReportConfiguration());
    }
}
