using Frontex.Core.Constants;
using Frontex.Core.Queries.Risk.Contracts;
using Frontex.Infrastructure.EntityFramework;
using Microsoft.EntityFrameworkCore;
using SimpleSoft.Mediator;

namespace Frontex.Core.Queries.Risk;

public class GetRiskOverviewQueryHandler(FrontexDbContext dbcontext) : IQueryHandler<GetRiskOverviewQuery, RiskOverviewResult>
{
    public async Task<RiskOverviewResult> HandleAsync(GetRiskOverviewQuery query, CancellationToken ct)
    {
        var activities = await dbcontext.FactBorderActivities
            .Include(f => f.EventType)
            .Include(f => f.Country)
            .AsNoTracking()
            .ToListAsync(ct);

        var riskEvents = activities
            .Where(a => a.EventType.EventTypeName.Equals(EventTypeNames.RiskEvent, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var irregularCrossings = activities
            .Where(a => a.EventType.EventTypeName.Equals(EventTypeNames.IrregularCrossing, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var totalRiskEvents = riskEvents.Sum(a => a.Quantity);
        var totalIrregularCrossings = irregularCrossings.Sum(a => a.Quantity);

        // Calculate risk score (0-100 scale)
        // Formula: weighted average based on risk events and irregular crossings
        // Risk events have higher weight (70%) than irregular crossings (30%)
        var totalActivities = activities.Sum(a => a.Quantity);
        var riskScore = totalActivities > 0
            ? Math.Round(
                ((decimal)totalRiskEvents / totalActivities * 70) +
                ((decimal)totalIrregularCrossings / totalActivities * 30),
                2)
            : 0;

        // Determine risk level
        var riskLevel = riskScore switch
        {
            >= 50 => "Critical",
            >= 30 => "High",
            >= 15 => "Medium",
            _ => "Low"
        };

        var summary = new RiskSummary
        {
            TotalRiskEvents = totalRiskEvents,
            TotalIrregularCrossings = totalIrregularCrossings,
            RiskScore = riskScore,
            RiskLevel = riskLevel
        };

        // Group by event type (only risk-related events)
        var riskRelatedActivities = activities
            .Where(a => a.EventType.EventTypeName.Equals(EventTypeNames.RiskEvent, StringComparison.OrdinalIgnoreCase) ||
                       a.EventType.EventTypeName.Equals(EventTypeNames.IrregularCrossing, StringComparison.OrdinalIgnoreCase))
            .ToList();

        var totalRiskRelated = riskRelatedActivities.Sum(a => a.Quantity);

        var eventsByType = riskRelatedActivities
            .GroupBy(a => a.EventType.EventTypeName)
            .Select(g => new RiskByEventType
            {
                EventTypeName = g.Key,
                EventCount = g.Sum(a => a.Quantity),
                Percentage = totalRiskRelated > 0
                    ? Math.Round((decimal)g.Sum(a => a.Quantity) / totalRiskRelated * 100, 2)
                    : 0
            })
            .OrderByDescending(e => e.EventCount)
            .ToList();

        // Group by country (only risk-related events)
        var riskByCountry = riskRelatedActivities
            .GroupBy(a => new { a.Country.CountryName, a.Country.CountryCode })
            .Select(g =>
            {
                var countryRiskEvents = g
                    .Where(a => a.EventType.EventTypeName.Equals(EventTypeNames.RiskEvent, StringComparison.OrdinalIgnoreCase))
                    .Sum(a => a.Quantity);

                var countryIrregularCrossings = g
                    .Where(a => a.EventType.EventTypeName.Equals(EventTypeNames.IrregularCrossing, StringComparison.OrdinalIgnoreCase))
                    .Sum(a => a.Quantity);

                var countryTotal = g.Sum(a => a.Quantity);

                return new RiskByCountry
                {
                    CountryName = g.Key.CountryName,
                    CountryCode = g.Key.CountryCode,
                    RiskEvents = countryRiskEvents,
                    IrregularCrossings = countryIrregularCrossings,
                    TotalRiskActivities = countryTotal,
                    CountryRiskScore = countryTotal > 0
                        ? Math.Round(
                            ((decimal)countryRiskEvents / countryTotal * 70) +
                            ((decimal)countryIrregularCrossings / countryTotal * 30),
                            2)
                        : 0
                };
            })
            .OrderByDescending(c => c.CountryRiskScore)
            .ToList();

        return new RiskOverviewResult
        {
            Summary = summary,
            EventsByType = eventsByType,
            RiskByCountry = riskByCountry
        };
    }
}
