using HydrantManager.Domain.Builders;
using HydrantManager.Domain.Common;
using HydrantManager.Domain.Entities;
using HydrantManager.Domain.Enums;
using HydrantManager.Domain.Events;
using Shouldly;
using Xunit;

namespace HydrantManager.Domain.Tests;

public sealed class InspectionReportTests
{
    [Fact]
    public void Complete_Should_Fail_When_Required_Checklist_Items_Are_Missing()
    {
        var template = ChecklistTemplateBuilder.Create()
            .WithName("Standard")
            .AddItem("Hinweisschild lesbar", ChecklistItemType.TriState, isRequired: true)
            .AddItem("Notizen", ChecklistItemType.Text, isRequired: false)
            .Build()
            .Value;

        var report = InspectionReport.Start(
            Guid.NewGuid(),
            template.Id,
            Guid.NewGuid(),
            DateTimeOffset.UtcNow).Value;

        var result = report.Complete(template, HydrantStatus.Operational, DateTimeOffset.UtcNow);

        result.IsFailure.ShouldBeTrue();
        result.Error.Code.ShouldBe("InspectionReport.MissingRequiredAnswers");
    }

    [Fact]
    public void Complete_Should_Succeed_And_Raise_Event_When_Required_Items_Answered()
    {
        var template = ChecklistTemplateBuilder.Create()
            .WithName("Standard")
            .AddItem("Hinweisschild lesbar", ChecklistItemType.TriState, isRequired: true)
            .Build()
            .Value;

        var requiredItem = template.Items.Single();
        var now = DateTimeOffset.UtcNow;

        var report = InspectionReport.Start(
            Guid.NewGuid(),
            template.Id,
            Guid.NewGuid(),
            now).Value;

        report.SetAnswer(requiredItem.Id, ChecklistAnswerStatus.Pass, "OK").IsSuccess.ShouldBeTrue();
        report.AttachPhoto("inspections/photo1.jpg", "photo1.jpg", "image/jpeg", 1024, now).IsSuccess.ShouldBeTrue();

        var completeResult = report.Complete(template, HydrantStatus.Operational, now.AddMinutes(5), "Alles i.O.");

        completeResult.IsSuccess.ShouldBeTrue();
        report.Status.ShouldBe(InspectionStatus.Completed);
        report.DomainEvents.Single().ShouldBeOfType<InspectionCompletedEvent>();

        var submitResult = report.MarkSubmittedToAuthority(now.AddMinutes(10));
        submitResult.IsSuccess.ShouldBeTrue();
        report.Status.ShouldBe(InspectionStatus.SubmittedToAuthority);
    }
}
