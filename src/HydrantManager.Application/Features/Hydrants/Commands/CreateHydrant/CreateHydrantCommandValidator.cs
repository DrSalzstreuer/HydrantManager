using FluentValidation;
using HydrantManager.Domain.ValueObjects;

namespace HydrantManager.Application.Features.Hydrants.Commands;

public sealed class CreateHydrantCommandValidator : AbstractValidator<CreateHydrantCommand>
{
    public CreateHydrantCommandValidator()
    {
        RuleFor(x => x.Number)
            .NotEmpty().WithMessage("Hydrant number is required.")
            .MaximumLength(HydrantNumber.MaxLength);

        RuleFor(x => x.Latitude).InclusiveBetween(-90m, 90m);
        RuleFor(x => x.Longitude).InclusiveBetween(-180m, 180m);

        RuleFor(x => x.NominalDiameterMm)
            .InclusiveBetween(1, 1000)
            .When(x => x.NominalDiameterMm.HasValue);

        RuleFor(x => x.FlowRateLitersPerMin)
            .InclusiveBetween(1, 20000)
            .When(x => x.FlowRateLitersPerMin.HasValue);

        RuleFor(x => x.Street).MaximumLength(200);
        RuleFor(x => x.LocationHint).MaximumLength(300);
        RuleFor(x => x.Notes).MaximumLength(2000);
    }
}
