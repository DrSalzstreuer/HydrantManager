using HydrantManager.Application.Common.Security;
using HydrantManager.Application.Features.Hydrants.Commands;
using HydrantManager.Application.Features.Hydrants.Queries;
using HydrantManager.Domain.Common;
using HydrantManager.Domain.Enums;
using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HydrantManager.Web.Controllers.Api;

[ApiController]
[Route("api/hydrants")]
[Authorize]
public sealed class HydrantsApiController(IMediator mediator) : ControllerBase
{
    [HttpGet("map-points")]
    [Authorize(Policy = Permissions.Hydrants.Read)]
    public async Task<IActionResult> GetMapPoints(
        [FromQuery] bool onlyMineToday = false,
        [FromQuery] HydrantStatus? status = null,
        CancellationToken cancellationToken = default)
    {
        var points = await mediator.Send(
            new GetHydrantMapPointsQuery(status, onlyMineToday),
            cancellationToken);

        return Ok(points);
    }

    [HttpGet("{id:guid}")]
    [Authorize(Policy = Permissions.Hydrants.Read)]
    public async Task<IActionResult> GetById(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetHydrantByIdQuery(id), cancellationToken);
        return result.Match(Ok, MapError);
    }

    [HttpPost]
    [Authorize(Policy = Permissions.Hydrants.Create)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(
        [FromBody] CreateHydrantRequest request,
        CancellationToken cancellationToken)
    {
        var command = new CreateHydrantCommand(
            request.Number,
            request.Type,
            request.Status,
            request.Latitude,
            request.Longitude,
            request.NominalDiameterMm,
            request.FlowRateLitersPerMin,
            request.Street,
            request.LocationHint,
            request.Notes);

        var result = await mediator.Send(command, cancellationToken);
        return result.Match(
            dto => CreatedAtAction(nameof(GetById), new { id = dto.Id }, dto),
            MapError);
    }

    [HttpPut("{id:guid}")]
    [Authorize(Policy = Permissions.Hydrants.Update)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Update(
        Guid id,
        [FromBody] UpdateHydrantRequest request,
        CancellationToken cancellationToken)
    {
        var command = new UpdateHydrantCommand(
            id,
            request.Number,
            request.Type,
            request.Status,
            request.Latitude,
            request.Longitude,
            request.NominalDiameterMm,
            request.FlowRateLitersPerMin,
            request.Street,
            request.LocationHint,
            request.Notes,
            request.ExpectedRowVersion,
            request.BaseSnapshot,
            request.ForceOverwrite);

        var result = await mediator.Send(command, cancellationToken);
        return result.Match(Ok, MapError);
    }

    [HttpDelete("{id:guid}")]
    [Authorize(Policy = Permissions.Hydrants.Delete)]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new DeleteHydrantCommand(id), cancellationToken);
        return result.Match(NoContent, MapError);
    }

    private IActionResult MapError(Error error) =>
        error.Type switch
        {
            ErrorType.Validation => BadRequest(error),
            ErrorType.NotFound => NotFound(error),
            ErrorType.ConcurrencyConflict => Conflict(error),
            ErrorType.Conflict => Conflict(error),
            ErrorType.Forbidden => Forbid(),
            ErrorType.Unauthorized => Unauthorized(),
            _ => StatusCode(StatusCodes.Status500InternalServerError, error)
        };
}
