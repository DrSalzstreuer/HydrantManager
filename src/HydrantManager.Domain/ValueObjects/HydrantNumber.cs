using HydrantManager.Domain.Common;

namespace HydrantManager.Domain.ValueObjects;

public readonly record struct HydrantNumber
{
    public const int MaxLength = 32;

    private HydrantNumber(string value)
    {
        Value = value;
    }

    public string Value { get; }

    public static Result<HydrantNumber> Create(string? value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return Result.Failure<HydrantNumber>(
                Error.Validation("HydrantNumber.Empty", "Hydrant number must not be empty."));
        }

        var normalized = value.Trim().ToUpperInvariant();
        if (normalized.Length > MaxLength)
        {
            return Result.Failure<HydrantNumber>(
                Error.Validation("HydrantNumber.TooLong", $"Hydrant number must not exceed {MaxLength} characters."));
        }

        return Result.Success(new HydrantNumber(normalized));
    }

    public override string ToString() => Value ?? string.Empty;
}
