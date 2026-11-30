using FluentValidation;

namespace HydrantManager.Application.Features.Hydrants.Queries;

/// <summary>
/// Validiert die Eingaben für <see cref="GetHydrantAtPointInTimeQuery"/>.
/// </summary>
public sealed class GetHydrantAtPointInTimeQueryValidator : AbstractValidator<GetHydrantAtPointInTimeQuery>
{
    public GetHydrantAtPointInTimeQueryValidator()
    {
        RuleFor(x => x.HydrantId)
            .NotEmpty()
            .WithMessage("HydrantId must not be empty.");

        RuleFor(x => x.PointInTimeUtc)
            .NotEmpty()
            .WithMessage("PointInTimeUtc must not be empty.");
    }
}
