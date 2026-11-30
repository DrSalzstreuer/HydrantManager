using System.ComponentModel.DataAnnotations;
using HydrantManager.Application.Common.Security;
using HydrantManager.Application.Features.Hydrants.Commands;
using HydrantManager.Application.Features.Hydrants.Dtos;
using HydrantManager.Application.Features.Hydrants.Queries;
using HydrantManager.Domain.Common;
using HydrantManager.Domain.Enums;
using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ModelBinding;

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

    /// <summary>
    /// Retrieves the full chronological temporal change history for a hydrant.
    /// </summary>
    /// <param name="id">The unique identifier of the hydrant.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The list of temporal history snapshots ordered from newest to oldest.</returns>
    /// <response code="200">Returns the chronological temporal history entries.</response>
    /// <response code="400">Returned when the provided hydrant identifier is empty.</response>
    /// <response code="401">Returned when the caller is not authenticated.</response>
    /// <response code="403">Returned when the caller lacks the required read permission.</response>
    /// <response code="404">Returned when no temporal history exists for the specified hydrant.</response>
    [HttpGet("{id:guid}/history")]
    [Authorize(Policy = Permissions.Hydrants.Read)]
    [ProducesResponseType(typeof(IReadOnlyList<HydrantHistoryEntryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetHistory(Guid id, CancellationToken cancellationToken)
    {
        var result = await mediator.Send(new GetHydrantHistoryQuery(id), cancellationToken);
        return result.Match(Ok, MapError);
    }

    /// <summary>
    /// Reconstructs the state of a hydrant as it existed at a specific UTC point in time.
    /// </summary>
    /// <param name="id">The unique identifier of the hydrant.</param>
    /// <param name="pointInTimeUtc">The UTC timestamp at which the temporal snapshot should be evaluated.</param>
    /// <param name="cancellationToken">A token to cancel the asynchronous operation.</param>
    /// <returns>The hydrant representation valid at the requested UTC timestamp.</returns>
    /// <response code="200">Returns the hydrant snapshot valid at the requested point in time.</response>
    /// <response code="400">Returned when the provided hydrant identifier is empty or the point-in-time timestamp is missing or invalid.</response>
    /// <response code="401">Returned when the caller is not authenticated.</response>
    /// <response code="403">Returned when the caller lacks the required read permission.</response>
    /// <response code="404">Returned when the hydrant did not exist at the specified point in time.</response>
    [HttpGet("{id:guid}/history/as-of")]
    [Authorize(Policy = Permissions.Hydrants.Read)]
    [ProducesResponseType(typeof(HydrantDto), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ValidationProblemDetails), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(Error), StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetHistoryAsOf(
        Guid id,
        [FromQuery, BindRequired, Required] DateTimeOffset? pointInTimeUtc,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new GetHydrantAtPointInTimeQuery(id, pointInTimeUtc.GetValueOrDefault()),
            cancellationToken);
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
