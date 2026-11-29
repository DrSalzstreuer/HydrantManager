using HydrantManager.Application.Common.Security;
using HydrantManager.Application.Features.Routes.Queries;
using Mediator;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace HydrantManager.Web.Controllers.Api;

[ApiController]
[Route("api/routes")]
[Authorize]
public sealed class RoutesApiController(IMediator mediator) : ControllerBase
{
    [HttpGet("my-today")]
    [Authorize(Policy = Permissions.Routes.Read)]
    public async Task<IActionResult> GetMyToday(CancellationToken cancellationToken)
    {
        var routes = await mediator.Send(new GetMyAssignedRoutesQuery(), cancellationToken);
        return Ok(routes);
    }
}
