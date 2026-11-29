using System.Text;
using HydrantManager.Application.Common.Interfaces;
using HydrantManager.Domain.Entities;

namespace HydrantManager.Infrastructure.Reporting;

/// <summary>
/// Baseline authority protocol generator hook (ready to be backed by Telerik Document Processing in Milestone 2).
/// </summary>
public sealed class InspectionPdfGenerator : IInspectionPdfGenerator
{
    public Task<byte[]> GenerateProtocolAsync(
        InspectionReport report,
        Hydrant hydrant,
        ChecklistTemplate template,
        CancellationToken cancellationToken = default)
    {
        var sb = new StringBuilder();
        sb.AppendLine("HYDRANTENDIENST WARTUNGSPROTOKOLL");
        sb.AppendLine($"Protokoll-ID: {report.Id}");
        sb.AppendLine($"Hydrant: {hydrant.Number.Value} ({hydrant.Type})");
        sb.AppendLine($"Standort: {hydrant.Street} ({hydrant.Location.Latitude}, {hydrant.Location.Longitude})");
        sb.AppendLine($"Checkliste: {template.Name} v{template.Version}");
        sb.AppendLine($"Status: {report.Status}");
        sb.AppendLine($"Ergebnis: {report.ResultingHydrantStatus}");
        sb.AppendLine($"Abgeschlossen am (UTC): {report.CompletedAtUtc:yyyy-MM-dd HH:mm}");
        sb.AppendLine($"Notizen: {report.SummaryNotes}");

        return Task.FromResult(Encoding.UTF8.GetBytes(sb.ToString()));
    }
}
