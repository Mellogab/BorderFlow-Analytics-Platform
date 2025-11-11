using Frontex.Core.Queries.Border.Contracts;
using Microsoft.AspNetCore.Mvc;
using SimpleSoft.Mediator;

namespace Frontex.Controllers;

/// <summary>
/// Controller for Border Flow Analytics
/// Provides endpoints for border activity analysis including entries, exits, and irregular crossings
/// </summary>
[ApiController]
[Route("api/analytics")]
[Produces("application/json")]
public class BorderFlowController(IMediator mediator, ILogger<BorderFlowController> logger) : ControllerBase
{
    /// <summary>
    /// Gets the Border Flow Overview dashboard data
    /// Returns aggregated data for total entries, exits, irregular crossings, time series and rankings
    /// </summary>
    /// <returns>Border flow analytics including summary, time series, and rankings</returns>
    /// <response code="200">Returns the border flow overview data</response>
    /// <response code="500">If an error occurs while processing the request</response>
    [HttpGet("border-flow")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(BorderFlowResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetBorderFlowOverview(CancellationToken ct)
    {
        try
        {
            logger.LogInformation("Processing Border Flow Overview request");

            var query = new GetBorderFlowOverviewQuery();
            var result = await mediator.FetchAsync(query, ct);

            logger.LogInformation("Border Flow Overview request completed successfully");
            return Ok(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing Border Flow Overview request");
            return StatusCode(500, new { error = "An error occurred while processing the border flow overview request" });
        }
    }
}
