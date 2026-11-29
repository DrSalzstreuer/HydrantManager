using HydrantManager.Domain.Common;

namespace HydrantManager.Domain.Events;

public readonly record struct HydrantCreatedEvent(
    Guid HydrantId,
    string Number,
    DateTimeOffset OccurredOnUtc) : IDomainEvent;
