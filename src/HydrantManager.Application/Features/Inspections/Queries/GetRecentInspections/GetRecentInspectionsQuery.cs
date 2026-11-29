using Mediator;

namespace HydrantManager.Application.Features.Inspections.Queries;

public sealed record GetRecentInspectionsQuery(int Take = 50) : IQuery<IReadOnlyList<InspectionSummaryDto>>;
