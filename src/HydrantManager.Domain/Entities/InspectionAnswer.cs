using HydrantManager.Domain.Common;
using HydrantManager.Domain.Enums;

namespace HydrantManager.Domain.Entities;

public sealed class InspectionAnswer : Entity
{
    private InspectionAnswer()
    {
    }

    internal InspectionAnswer(
        Guid id,
        Guid inspectionReportId,
        Guid checklistTemplateItemId,
        ChecklistAnswerStatus status,
        string? value,
        string? notes) : base(id)
    {
        InspectionReportId = inspectionReportId;
        ChecklistTemplateItemId = checklistTemplateItemId;
        Status = status;
        Value = value;
        Notes = notes;
    }

    public Guid InspectionReportId { get; private set; }
    public Guid ChecklistTemplateItemId { get; private set; }
    public ChecklistAnswerStatus Status { get; private set; }
    public string? Value { get; private set; }
    public string? Notes { get; private set; }

    internal void Update(ChecklistAnswerStatus status, string? value, string? notes)
    {
        Status = status;
        Value = value;
        Notes = notes;
    }
}
