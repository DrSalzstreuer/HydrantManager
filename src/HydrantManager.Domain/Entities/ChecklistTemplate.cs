using HydrantManager.Domain.Common;
using HydrantManager.Domain.Enums;

namespace HydrantManager.Domain.Entities;

public sealed class ChecklistTemplate : AggregateRoot
{
    private readonly List<ChecklistTemplateItem> _items = [];

    private ChecklistTemplate()
    {
    }

    private ChecklistTemplate(Guid id, string name, string? description, int version, bool isActive)
        : base(id)
    {
        Name = name;
        Description = description;
        Version = version;
        IsActive = isActive;
    }

    public string Name { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public int Version { get; private set; }
    public bool IsActive { get; private set; }

    public IReadOnlyCollection<ChecklistTemplateItem> Items => _items.AsReadOnly();

    public static Result<ChecklistTemplate> Create(string name, string? description = null, int version = 1, bool isActive = true)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return Result.Failure<ChecklistTemplate>(
                Error.Validation("ChecklistTemplate.EmptyName", "Checklist template name must not be empty."));
        }

        if (version <= 0)
        {
            return Result.Failure<ChecklistTemplate>(
                Error.Validation("ChecklistTemplate.InvalidVersion", "Checklist version must be positive."));
        }

        return Result.Success(new ChecklistTemplate(
            Guid.NewGuid(),
            name.Trim(),
            description?.Trim(),
            version,
            isActive));
    }

    public Result<ChecklistTemplateItem> AddItem(
        string title,
        ChecklistItemType itemType,
        bool isRequired,
        int sortOrder,
        string? description = null,
        string? expectedRangeHint = null)
    {
        if (string.IsNullOrWhiteSpace(title))
        {
            return Result.Failure<ChecklistTemplateItem>(
                Error.Validation("ChecklistTemplateItem.EmptyTitle", "Checklist item title must not be empty."));
        }

        var item = new ChecklistTemplateItem(
            Guid.NewGuid(),
            Id,
            title.Trim(),
            description?.Trim(),
            itemType,
            isRequired,
            sortOrder,
            expectedRangeHint?.Trim());

        _items.Add(item);
        return Result.Success(item);
    }

    public void SetActive(bool isActive) => IsActive = isActive;
}
