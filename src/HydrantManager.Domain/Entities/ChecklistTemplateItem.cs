using HydrantManager.Domain.Common;
using HydrantManager.Domain.Enums;

namespace HydrantManager.Domain.Entities;

public sealed class ChecklistTemplateItem : Entity
{
    private ChecklistTemplateItem()
    {
    }

    internal ChecklistTemplateItem(
        Guid id,
        Guid checklistTemplateId,
        string title,
        string? description,
        ChecklistItemType itemType,
        bool isRequired,
        int sortOrder,
        string? expectedRangeHint) : base(id)
    {
        ChecklistTemplateId = checklistTemplateId;
        Title = title;
        Description = description;
        ItemType = itemType;
        IsRequired = isRequired;
        SortOrder = sortOrder;
        ExpectedRangeHint = expectedRangeHint;
    }

    public Guid ChecklistTemplateId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string? Description { get; private set; }
    public ChecklistItemType ItemType { get; private set; }
    public bool IsRequired { get; private set; }
    public int SortOrder { get; private set; }
    public string? ExpectedRangeHint { get; private set; }
}
