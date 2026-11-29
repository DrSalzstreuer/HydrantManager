using HydrantManager.Domain.Common;
using HydrantManager.Domain.Enums;

namespace HydrantManager.Domain.Events;

public readonly record struct HydrantUpdatedEvent(
    Guid HydrantId,
    string Number,
    HydrantStatus Status,
    DateTimeOffset OccurredOnUtc) : IDomainEvent;
