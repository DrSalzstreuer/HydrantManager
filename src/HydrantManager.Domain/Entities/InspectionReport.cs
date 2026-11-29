using HydrantManager.Domain.Common;
using HydrantManager.Domain.Enums;
using HydrantManager.Domain.Events;

namespace HydrantManager.Domain.Entities;

public sealed class InspectionReport : AggregateRoot
{
    private readonly List<InspectionAnswer> _answers = [];
    private readonly List<InspectionPhoto> _photos = [];

    private InspectionReport()
    {
    }

    private InspectionReport(
        Guid id,
        Guid hydrantId,
        Guid checklistTemplateId,
        Guid inspectorUserId,
        Guid? maintenanceRouteId,
        DateTimeOffset startedAtUtc) : base(id)
    {
        HydrantId = hydrantId;
        ChecklistTemplateId = checklistTemplateId;
        InspectorUserId = inspectorUserId;
        MaintenanceRouteId = maintenanceRouteId;
        StartedAtUtc = startedAtUtc;
        Status = InspectionStatus.InProgress;
    }

    public Guid HydrantId { get; private set; }
    public Guid ChecklistTemplateId { get; private set; }
    public Guid? MaintenanceRouteId { get; private set; }
    public Guid InspectorUserId { get; private set; }
    public InspectionStatus Status { get; private set; }
    public HydrantStatus? ResultingHydrantStatus { get; private set; }
    public DateTimeOffset StartedAtUtc { get; private set; }
    public DateTimeOffset? CompletedAtUtc { get; private set; }
    public DateTimeOffset? SubmittedToAuthorityAtUtc { get; private set; }
    public string? SummaryNotes { get; private set; }

    public IReadOnlyCollection<InspectionAnswer> Answers => _answers.AsReadOnly();
    public IReadOnlyCollection<InspectionPhoto> Photos => _photos.AsReadOnly();

    public static Result<InspectionReport> Start(
        Guid hydrantId,
        Guid checklistTemplateId,
        Guid inspectorUserId,
        DateTimeOffset startedAtUtc,
        Guid? maintenanceRouteId = null)
    {
        if (hydrantId == Guid.Empty)
        {
            return Result.Failure<InspectionReport>(
                Error.Validation("InspectionReport.InvalidHydrant", "Hydrant ID must not be empty."));
        }

        if (checklistTemplateId == Guid.Empty)
        {
            return Result.Failure<InspectionReport>(
                Error.Validation("InspectionReport.InvalidTemplate", "Checklist template ID must not be empty."));
        }

        if (inspectorUserId == Guid.Empty)
        {
            return Result.Failure<InspectionReport>(
                Error.Validation("InspectionReport.InvalidInspector", "Inspector user ID must not be empty."));
        }

        return Result.Success(new InspectionReport(
            Guid.NewGuid(),
            hydrantId,
            checklistTemplateId,
            inspectorUserId,
            maintenanceRouteId,
            startedAtUtc));
    }

    public Result SetAnswer(
        Guid checklistTemplateItemId,
        ChecklistAnswerStatus answerStatus,
        string? value = null,
        string? notes = null)
    {
        if (Status is InspectionStatus.Completed or InspectionStatus.SubmittedToAuthority)
        {
            return Result.Failure(Error.Conflict(
                "InspectionReport.Locked",
                "Cannot modify answers on a completed or submitted inspection report."));
        }

        var existing = _answers.FirstOrDefault(a => a.ChecklistTemplateItemId == checklistTemplateItemId);
        if (existing is not null)
        {
            existing.Update(answerStatus, value?.Trim(), notes?.Trim());
            return Result.Success();
        }

        _answers.Add(new InspectionAnswer(
            Guid.NewGuid(),
            Id,
            checklistTemplateItemId,
            answerStatus,
            value?.Trim(),
            notes?.Trim()));

        return Result.Success();
    }

    public Result<InspectionPhoto> AttachPhoto(
        string storageKey,
        string originalFileName,
        string contentType,
        long fileSizeBytes,
        DateTimeOffset capturedAtUtc,
        string? caption = null)
    {
        if (string.IsNullOrWhiteSpace(storageKey) || string.IsNullOrWhiteSpace(originalFileName))
        {
            return Result.Failure<InspectionPhoto>(
                Error.Validation("InspectionPhoto.InvalidFile", "Storage key and filename are required."));
        }

        if (fileSizeBytes <= 0)
        {
            return Result.Failure<InspectionPhoto>(
                Error.Validation("InspectionPhoto.EmptyFile", "File size must be positive."));
        }

        var photo = new InspectionPhoto(
            Guid.NewGuid(),
            Id,
            storageKey.Trim(),
            originalFileName.Trim(),
            contentType.Trim(),
            fileSizeBytes,
            caption?.Trim(),
            capturedAtUtc);

        _photos.Add(photo);
        return Result.Success(photo);
    }

    public Result Complete(
        ChecklistTemplate template,
        HydrantStatus resultingHydrantStatus,
        DateTimeOffset completedAtUtc,
        string? summaryNotes = null)
    {
        if (Status is InspectionStatus.Completed or InspectionStatus.SubmittedToAuthority)
        {
            return Result.Failure(Error.Conflict(
                "InspectionReport.AlreadyCompleted",
                "Inspection report is already completed."));
        }

        var requiredItemIds = template.Items
            .Where(i => i.IsRequired)
            .Select(i => i.Id)
            .ToHashSet();

        var answeredItemIds = _answers
            .Select(a => a.ChecklistTemplateItemId)
            .ToHashSet();

        var missingCount = requiredItemIds.Count(id => !answeredItemIds.Contains(id));
        if (missingCount > 0)
        {
            return Result.Failure(Error.Validation(
                "InspectionReport.MissingRequiredAnswers",
                $"{missingCount} required checklist item(s) have not been answered."));
        }

        ResultingHydrantStatus = resultingHydrantStatus;
        CompletedAtUtc = completedAtUtc;
        SummaryNotes = summaryNotes?.Trim();
        Status = InspectionStatus.Completed;

        RaiseDomainEvent(new InspectionCompletedEvent(
            Id,
            HydrantId,
            resultingHydrantStatus,
            completedAtUtc));

        return Result.Success();
    }

    public Result MarkSubmittedToAuthority(DateTimeOffset submittedAtUtc)
    {
        if (Status != InspectionStatus.Completed)
        {
            return Result.Failure(Error.Validation(
                "InspectionReport.MustBeCompletedFirst",
                "Inspection report must be completed before submitting to authority."));
        }

        SubmittedToAuthorityAtUtc = submittedAtUtc;
        Status = InspectionStatus.SubmittedToAuthority;
        return Result.Success();
    }
}
