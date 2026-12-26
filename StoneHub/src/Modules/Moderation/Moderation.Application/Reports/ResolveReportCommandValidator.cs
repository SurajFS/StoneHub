using FluentValidation;

namespace Moderation.Application.Reports;

public sealed class ResolveReportCommandValidator : AbstractValidator<ResolveReportCommand>
{
    public const int NoteMaxLength = 1000;

    public ResolveReportCommandValidator()
    {
        RuleFor(x => x.Note).MaximumLength(NoteMaxLength);
    }
}
