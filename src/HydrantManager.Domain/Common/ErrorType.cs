namespace HydrantManager.Domain.Common;

public enum ErrorType
{
    Failure = 0,
    Validation = 1,
    NotFound = 2,
    Conflict = 3,
    ConcurrencyConflict = 4,
    Forbidden = 5,
    Unauthorized = 6
}
