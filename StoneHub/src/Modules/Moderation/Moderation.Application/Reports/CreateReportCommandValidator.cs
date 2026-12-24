using FluentValidation;

namespace Moderation.Application.Reports;

public sealed class CreateReportCommandValidator : AbstractValidator<CreateReportCommand>
{
    public const int DetailsMaxLength = 1000;

    public CreateReportCommandValidator()
    {
        RuleFor(x => x.TargetId).NotEmpty();
        RuleFor(x => x.TargetType).IsInEnum();
        RuleFor(x => x.Reason).IsInEnum();
        RuleFor(x => x.Details).MaximumLength(DetailsMaxLength);
    }
}
