using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Moderation.Application.Reports;
using Moderation.Domain;

namespace Moderation.Infrastructure.Persistence;

public sealed class ReportConfiguration : IEntityTypeConfiguration<Report>
{
    private const int EnumMaxLength = 30;

    public void Configure(EntityTypeBuilder<Report> builder)
    {
        builder.ToTable("Reports");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.TargetType).IsRequired().HasConversion<string>().HasMaxLength(EnumMaxLength);
        builder.Property(x => x.Reason).IsRequired().HasConversion<string>().HasMaxLength(EnumMaxLength);
        builder.Property(x => x.Status).IsRequired().HasConversion<string>().HasMaxLength(EnumMaxLength);
        builder.Property(x => x.TargetLabel).IsRequired().HasMaxLength(200);
        builder.Property(x => x.Details).HasMaxLength(CreateReportCommandValidator.DetailsMaxLength);
        builder.Property(x => x.ResolutionNote).HasMaxLength(ResolveReportCommandValidator.NoteMaxLength);

        builder.HasIndex(x => new { x.Status, x.CreatedAt });
        builder.HasIndex(x => x.ReporterId);

        builder.Ignore(x => x.DomainEvents);
    }
}
