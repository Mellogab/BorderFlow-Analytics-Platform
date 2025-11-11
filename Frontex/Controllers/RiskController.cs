using Frontex.Core.Queries.Risk.Contracts;
using Microsoft.AspNetCore.Mvc;
using SimpleSoft.Mediator;

namespace Frontex.Controllers;

/// <summary>
/// Controller for Risk Analytics
/// Provides endpoints for risk analysis including risk events, risk score and country-level risk assessment
/// </summary>
[ApiController]
[Route("api/analytics")]
[Produces("application/json")]
public class RiskController(IMediator mediator, ILogger<RiskController> logger) : ControllerBase
{
    /// <summary>
    /// Gets the Risk Overview dashboard data
    /// Returns aggregated risk data including total events, risk score, events by type and risk by country
    /// </summary>
    /// <returns>Risk analytics including summary, events by type, and country-level risk data</returns>
    /// <response code="200">Returns the risk overview data</response>
    /// <response code="500">If an error occurs while processing the request</response>
    [HttpGet("risk-overview")]
    [Produces("application/json")]
    [ProducesResponseType(typeof(RiskOverviewResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<IActionResult> GetRiskOverview(CancellationToken ct)
    {
        try
        {
            logger.LogInformation("Processing Risk Overview request");

            var query = new GetRiskOverviewQuery();
            var result = await mediator.FetchAsync(query, ct);

            logger.LogInformation("Risk Overview request completed successfully. Risk Score: {RiskScore}, Risk Level: {RiskLevel}",
                result.Summary.RiskScore, result.Summary.RiskLevel);

            return Ok(result);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing Risk Overview request");
            return StatusCode(500, new { error = "An error occurred while processing the risk overview request" });
        }
    }
}

