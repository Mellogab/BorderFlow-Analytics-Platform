using Frontex.Core.Constants;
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
                .Where(a => a.EventType.EventTypeName.Equals(EventTypeNames.Entry, StringComparison.OrdinalIgnoreCase))
                .Sum(a => a.Quantity),
            TotalExits = activities
                .Where(a => a.EventType.EventTypeName.Equals(EventTypeNames.Exit, StringComparison.OrdinalIgnoreCase))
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
                Entries = g.Where(a => a.EventType.EventTypeName.Equals(EventTypeNames.Entry, StringComparison.OrdinalIgnoreCase))
                    .Sum(a => a.Quantity),
                Exits = g.Where(a => a.EventType.EventTypeName.Equals(EventTypeNames.Exit, StringComparison.OrdinalIgnoreCase))
                    .Sum(a => a.Quantity),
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
                Entries = g.Where(a => a.EventType.EventTypeName.Equals(EventTypeNames.Entry, StringComparison.OrdinalIgnoreCase))
                    .Sum(a => a.Quantity),
                Exits = g.Where(a => a.EventType.EventTypeName.Equals(EventTypeNames.Exit, StringComparison.OrdinalIgnoreCase))
                    .Sum(a => a.Quantity),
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
                Entries = g.Where(a => a.EventType.EventTypeName.Equals(EventTypeNames.Entry, StringComparison.OrdinalIgnoreCase))
                    .Sum(a => a.Quantity),
                Exits = g.Where(a => a.EventType.EventTypeName.Equals(EventTypeNames.Exit, StringComparison.OrdinalIgnoreCase))
                    .Sum(a => a.Quantity),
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
    /// - A passenger has an Entry to a country/area without a corresponding Exit
    /// - A passenger has an Exit from a country/area without a corresponding Entry
    /// - A passenger has consecutive Entries or Exits without alternation
    ///
    /// Important: The Schengen Area is treated as a single border control zone.
    /// Entry/Exit in any Schengen country is considered as Entry/Exit to the entire Schengen Area.
    /// </summary>
    private IReadOnlyCollection<FactBorderActivity> CalculateIrregularCrossings(List<FactBorderActivity> activities)
    {
        var irregularities = new List<FactBorderActivity>();

        // Filter only Entry and Exit events
        var entryExitActivities = activities
            .Where(a => a.EventType.EventTypeName.Equals(EventTypeNames.Entry, StringComparison.OrdinalIgnoreCase) ||
                       a.EventType.EventTypeName.Equals(EventTypeNames.Exit, StringComparison.OrdinalIgnoreCase))
            .ToArray();

        var passengerGroups = entryExitActivities.GroupBy(a => a.PassengerId);

        foreach (var passengerGroup in passengerGroups)
        {
            var areaGroups = passengerGroup
                .GroupBy(a => a.Country.IsSchengenArea ? AreaIdentifiers.SchengenArea : a.Country.CountryCode)
                .ToArray();

            foreach (var areaGroup in areaGroups)
            {
                var orderedActivities = areaGroup.OrderBy(a => a.Date.Date).ToArray();

                var entries = orderedActivities
                    .Where(a => a.EventType.EventTypeName.Equals(EventTypeNames.Entry, StringComparison.OrdinalIgnoreCase))
                    .ToArray();
                var exits = orderedActivities
                    .Where(a => a.EventType.EventTypeName.Equals(EventTypeNames.Exit, StringComparison.OrdinalIgnoreCase))
                    .ToArray();

                if (entries.Length > exits.Length)
                {
                    var unmatchedEntries = entries.Skip(exits.Length);
                    irregularities.AddRange(unmatchedEntries);
                }

                if (exits.Length > entries.Length)
                {
                    var unmatchedExits = exits.Skip(entries.Length);
                    irregularities.AddRange(unmatchedExits);
                }

                for (int i = 0; i < orderedActivities.Length - 1; i++)
                {
                    var current = orderedActivities[i];
                    var next = orderedActivities[i + 1];

                    if (current.EventType.EventTypeName == next.EventType.EventTypeName)
                        if (!irregularities.Contains(next))
                            irregularities.Add(next);
                }
            }
        }

        return irregularities.Distinct().ToList();
    }
}
