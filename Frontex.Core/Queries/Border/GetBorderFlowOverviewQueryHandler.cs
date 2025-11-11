using Frontex.Core.Queries.Border.Contracts;
using Frontex.Infrastructure.EntityFramework;
using Frontex.Infrastructure.EntityFramework.Entities;
using Microsoft.EntityFrameworkCore;
using SimpleSoft.Mediator;

namespace Frontex.Core.Queries.Border;

public class GetBorderFlowOverviewQueryHandler(FrontexDbContext dbcontext) : IQueryHandler<GetBorderFlowOverviewQuery, BorderFlowResult>
{
    public async Task<BorderFlowResult> HandleAsync(GetBorderFlowOverviewQuery query, CancellationToken ct)
    {
        // Load all data with related dimensions
        var activities = await dbcontext.FactBorderActivities
            .Include(f => f.Date)
            .Include(f => f.Country)
            .Include(f => f.Checkpoint)
            .Include(f => f.EventType)
            .Include(f => f.Passenger)
            .AsNoTracking()
            .ToListAsync(ct);

        // Calculate irregular crossings dynamically
        // An irregular crossing occurs when there's an Entry without a corresponding Exit in the same country, or vice versa
        var irregularCrossings = CalculateIrregularCrossings(activities);

        // Calculate summary totals
        var summary = new BorderFlowSummary
        {
            TotalEntries = activities
                .Where(a => a.EventType.EventTypeName.Equals("Entry", StringComparison.OrdinalIgnoreCase))
                .Sum(a => a.Quantity),
            TotalExits = activities
                .Where(a => a.EventType.EventTypeName.Equals("Exit", StringComparison.OrdinalIgnoreCase))
                .Sum(a => a.Quantity),
            TotalIrregularCrossings = irregularCrossings.Count,
            TotalActivities = activities.Sum(a => a.Quantity)
        };

        // Group by date for time series
        var timeSeriesData = activities
            .GroupBy(a => new { a.Date.Date, a.Date.Year, a.Date.Month, a.Date.Day, a.Date.DayOfWeek })
            .Select(g => new BorderFlowByDate
            {
                Date = g.Key.Date,
                Year = g.Key.Year,
                Month = g.Key.Month,
                Day = g.Key.Day,
                DayOfWeek = g.Key.DayOfWeek,
                Entries = g.Where(a => a.EventType.EventTypeName.Equals("Entry", StringComparison.OrdinalIgnoreCase))
                    .Sum(a => a.Quantity),
                Exits = g.Where(a => a.EventType.EventTypeName.Equals("Exit", StringComparison.OrdinalIgnoreCase))
                    .Sum(a => a.Quantity),
                // Count irregularities for this date
                IrregularCrossings = irregularCrossings.Count(ic => ic.Date.Date == g.Key.Date),
                TotalActivities = g.Sum(a => a.Quantity)
            })
            .OrderBy(d => d.Date)
            .ToList();

        // Group by country for ranking
        var countryRanking = activities
            .GroupBy(a => new { a.Country.CountryName, a.Country.CountryCode, a.CountryId })
            .Select(g => new BorderFlowByCountry
            {
                CountryName = g.Key.CountryName,
                CountryCode = g.Key.CountryCode,
                Entries = g.Where(a => a.EventType.EventTypeName.Equals("Entry", StringComparison.OrdinalIgnoreCase))
                    .Sum(a => a.Quantity),
                Exits = g.Where(a => a.EventType.EventTypeName.Equals("Exit", StringComparison.OrdinalIgnoreCase))
                    .Sum(a => a.Quantity),
                // Count irregularities for this country
                IrregularCrossings = irregularCrossings.Count(ic => ic.CountryId == g.Key.CountryId),
                TotalActivities = g.Sum(a => a.Quantity)
            })
            .OrderByDescending(c => c.TotalActivities)
            .ToList();

        // Group by checkpoint for ranking
        var checkpointRanking = activities
            .GroupBy(a => new { a.Checkpoint.CheckpointName, a.Checkpoint.Latitude, a.Checkpoint.Longitude, a.CheckpointId })
            .Select(g => new BorderFlowByCheckpoint
            {
                CheckpointName = g.Key.CheckpointName,
                Latitude = g.Key.Latitude,
                Longitude = g.Key.Longitude,
                Entries = g.Where(a => a.EventType.EventTypeName.Equals("Entry", StringComparison.OrdinalIgnoreCase))
                    .Sum(a => a.Quantity),
                Exits = g.Where(a => a.EventType.EventTypeName.Equals("Exit", StringComparison.OrdinalIgnoreCase))
                    .Sum(a => a.Quantity),
                // Count irregularities for this checkpoint
                IrregularCrossings = irregularCrossings.Count(ic => ic.CheckpointId == g.Key.CheckpointId),
                TotalActivities = g.Sum(a => a.Quantity)
            })
            .OrderByDescending(c => c.TotalActivities)
            .ToList();

        return new BorderFlowResult
        {
            Summary = summary,
            TimeSeriesData = timeSeriesData,
            CountryRanking = countryRanking,
            CheckpointRanking = checkpointRanking
        };
    }

    /// <summary>
    /// Calculates irregular crossings based on Entry/Exit patterns
    /// An irregular crossing is identified when:
    /// - A passenger has an Entry to a country without a corresponding Exit
    /// - A passenger has an Exit from a country without a corresponding Entry
    /// </summary>
    private List<FactBorderActivity> CalculateIrregularCrossings(List<FactBorderActivity> activities)
    {
        var irregularities = new List<FactBorderActivity>();

        // Group activities by passenger and country
        var passengerActivities = activities
            .Where(a => a.EventType.EventTypeName.Equals("Entry", StringComparison.OrdinalIgnoreCase) ||
                       a.EventType.EventTypeName.Equals("Exit", StringComparison.OrdinalIgnoreCase))
            .GroupBy(a => new { a.PassengerId, a.CountryId })
            .ToList();

        foreach (var group in passengerActivities)
        {
            // Order by date to analyze sequence
            var orderedActivities = group.OrderBy(a => a.Date.Date).ToList();

            var entries = orderedActivities.Where(a => a.EventType.EventTypeName.Equals("Entry", StringComparison.OrdinalIgnoreCase)).ToList();
            var exits = orderedActivities.Where(a => a.EventType.EventTypeName.Equals("Exit", StringComparison.OrdinalIgnoreCase)).ToList();

            // Case 1: More entries than exits - unmatched entries are irregular
            if (entries.Count > exits.Count)
            {
                var unmatchedEntries = entries.Skip(exits.Count);
                irregularities.AddRange(unmatchedEntries);
            }

            // Case 2: More exits than entries - unmatched exits are irregular
            if (exits.Count > entries.Count)
            {
                var unmatchedExits = exits.Skip(entries.Count);
                irregularities.AddRange(unmatchedExits);
            }

            // Case 3: Check for wrong sequence (Exit before Entry)
            for (int i = 0; i < orderedActivities.Count - 1; i++)
            {
                var current = orderedActivities[i];
                var next = orderedActivities[i + 1];

                // If we have two consecutive exits or two consecutive entries, the second one is irregular
                if (current.EventType.EventTypeName == next.EventType.EventTypeName)
                {
                    if (!irregularities.Contains(next))
                    {
                        irregularities.Add(next);
                    }
                }
            }
        }

        return irregularities.Distinct().ToList();
    }
}
