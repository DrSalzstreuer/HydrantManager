using HydrantManager.Domain.Common;

namespace HydrantManager.Application.Common.Concurrency;

public readonly record struct ThreeWayFieldResolution<T>(
    T ResolvedValue,
    FieldConflict? Conflict);
