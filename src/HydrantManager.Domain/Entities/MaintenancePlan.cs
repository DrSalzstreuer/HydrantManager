using HydrantManager.Domain.Common;

namespace HydrantManager.Domain.Entities;

public sealed class MaintenancePlan : AggregateRoot
{
    private MaintenancePlan()
    {
    }

    private MaintenancePlan(
        Guid id,
        string name,
        string? description,
        int year,
        Guid checklistTemplateId,
        DateOnly scheduledStartDate,
        DateOnly scheduledEndDate,
        bool isActive) : base(id)
    {
        Name = name;
        Description = description;
        Year = year;
        ChecklistTemplateId = checklistTemplateId;
        ScheduledStartDate = scheduledStartDate;
        ScheduledEndDate = scheduledEndDate;
        IsActive = isActive;
    }

    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public int Year { get; private set; }
    public Guid ChecklistTemplateId { get; private set; }
    public DateOnly ScheduledStartDate { get; private set; }
    public DateOnly ScheduledEndDate { get; private set; }
    public bool IsActive { get; private set; }

    public static Result<MaintenancePlan> Create(
        string name,
        int year,
        Guid checklistTemplateId,
        DateOnly scheduledStartDate,
        DateOnly scheduledEndDate,
        string? description = null,
        bool isActive = true)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure<MaintenancePlan>(
                Error.Validation("MaintenancePlan.EmptyName", "Maintenance plan name must not be empty."));
        }

        if (checklistTemplateId == Guid.Empty)
        {
            return Result.Failure<MaintenancePlan>(
                Error.Validation("MaintenancePlan.InvalidChecklist", "Checklist template must be specified."));
        }

        if (scheduledEndDate < scheduledStartDate)
        {
            return Result.Failure<MaintenancePlan>(
                Error.Validation("MaintenancePlan.InvalidDateRange", "End date must not precede start date."));
        }

        return Result.Success(new MaintenancePlan(
            Guid.NewGuid(),
            name.Trim(),
            description?.Trim(),
            year,
            checklistTemplateId,
            scheduledStartDate,
            scheduledEndDate,
            isActive));
    }
}
