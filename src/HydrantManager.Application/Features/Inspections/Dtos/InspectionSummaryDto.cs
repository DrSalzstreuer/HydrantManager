using HydrantManager.Domain.Enums;

namespace HydrantManager.Application.Features.Inspections.Queries;

public sealed record InspectionSummaryDto(
    Guid Id,
    Guid HydrantId,
    string HydrantNumber,
    InspectionStatus Status,
    HydrantStatus? ResultingHydrantStatus,
    DateTimeOffset StartedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    DateTimeOffset? SubmittedToAuthorityAtUtc,
    int AnswerCount,
    int PhotoCount);
