using HydrantManager.Application.Common.Interfaces;
using HydrantManager.Application.Common.Security;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace HydrantManager.Web.Controllers.Api;

[ApiController]
[Route("api/inspections")]
[Authorize]
public sealed class InspectionsApiController(
    IApplicationDbContext dbContext,
    IInspectionPdfGenerator pdfGenerator) : ControllerBase
{
    [HttpGet("{id:guid}/protocol")]
    [Authorize(Policy = Permissions.Inspections.Export)]
    public async Task<IActionResult> ExportProtocol(Guid id, CancellationToken cancellationToken)
    {
        var report = await dbContext.InspectionReports
            .AsNoTracking()
            .Include(r => r.Answers)
            .Include(r => r.Photos)
            .FirstOrDefaultAsync(r => r.Id == id, cancellationToken);

        if (report is null)
        {
            return NotFound();
        }

        var hydrant = await dbContext.Hydrants
            .AsNoTracking()
            .FirstOrDefaultAsync(h => h.Id == report.HydrantId, cancellationToken);

        var template = await dbContext.ChecklistTemplates
            .AsNoTracking()
            .Include(t => t.Items)
            .FirstOrDefaultAsync(t => t.Id == report.ChecklistTemplateId, cancellationToken);

        if (hydrant is null || template is null)
        {
            return NotFound();
        }

        var bytes = await pdfGenerator.GenerateProtocolAsync(report, hydrant, template, cancellationToken);
        return File(bytes, "text/plain; charset=utf-8", $"wartungsprotokoll-{hydrant.Number.Value}-{report.Id:N}.txt");
    }
}
