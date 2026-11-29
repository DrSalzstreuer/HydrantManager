using HydrantManager.Domain.Common;
using HydrantManager.Domain.Enums;

namespace HydrantManager.Domain.Events;

public readonly record struct InspectionCompletedEvent(
    Guid InspectionReportId,
    Guid HydrantId,
    HydrantStatus ResultingStatus,
    DateTimeOffset OccurredOnUtc) : IDomainEvent;
