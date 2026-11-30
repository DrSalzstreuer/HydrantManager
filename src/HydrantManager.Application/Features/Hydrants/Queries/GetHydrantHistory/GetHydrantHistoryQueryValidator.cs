using FluentValidation;

namespace HydrantManager.Application.Features.Hydrants.Queries;

/// <summary>
/// Validiert die Eingaben für <see cref="GetHydrantHistoryQuery"/>.
/// </summary>
public sealed class GetHydrantHistoryQueryValidator : AbstractValidator<GetHydrantHistoryQuery>
{
    public GetHydrantHistoryQueryValidator()
    {
        RuleFor(x => x.HydrantId)
            .NotEmpty()
            .WithMessage("HydrantId must not be empty.");
    }
}
