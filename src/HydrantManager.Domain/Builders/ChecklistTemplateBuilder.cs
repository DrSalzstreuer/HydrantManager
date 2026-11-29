using HydrantManager.Domain.Common;
using HydrantManager.Domain.Entities;
using HydrantManager.Domain.Enums;

namespace HydrantManager.Domain.Builders;

public sealed class ChecklistTemplateBuilder
{
    private string _name = string.Empty;
    private string? _description;
    private int _version = 1;
    private bool _isActive = true;
    private readonly List<(string Title, ChecklistItemType Type, bool Required, string? Description, string? RangeHint)> _items = [];

    public static ChecklistTemplateBuilder Create() => new();

    public ChecklistTemplateBuilder WithName(string name)
    {
        _name = name;
        return this;
    }

    public ChecklistTemplateBuilder WithDescription(string? description)
    {
        _description = description;
        return this;
    }

    public ChecklistTemplateBuilder WithVersion(int version)
    {
        _version = version;
        return this;
    }

    public ChecklistTemplateBuilder IsActive(bool isActive)
    {
        _isActive = isActive;
        return this;
    }

    public ChecklistTemplateBuilder AddItem(
        string title,
        ChecklistItemType itemType = ChecklistItemType.TriState,
        bool isRequired = true,
        string? description = null,
        string? expectedRangeHint = null)
    {
        _items.Add((title, itemType, isRequired, description, expectedRangeHint));
        return this;
    }

    public Result<ChecklistTemplate> Build()
    {
        var templateResult = ChecklistTemplate.Create(_name, _description, _version, _isActive);
        if (templateResult.IsFailure)
        {
            return templateResult;
        }

        var template = templateResult.Value;
        for (var i = 0; i < _items.Count; i++)
        {
            var item = _items[i];
            var addResult = template.AddItem(
                item.Title,
                item.Type,
                item.Required,
                i + 1,
                item.Description,
                item.RangeHint);

            if (addResult.IsFailure)
            {
                return Result.Failure<ChecklistTemplate>(addResult.Error);
            }
        }

        return Result.Success(template);
    }
}
