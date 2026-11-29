using HydrantManager.Domain.Entities;

namespace HydrantManager.Application.Common.Interfaces;

public interface IInspectionPdfGenerator
{
    Task<byte[]> GenerateProtocolAsync(
        InspectionReport report,
        Hydrant hydrant,
        ChecklistTemplate checklistTemplate,
        CancellationToken cancellationToken = default);
}
