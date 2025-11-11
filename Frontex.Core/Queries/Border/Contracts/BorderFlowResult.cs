namespace Frontex.Core.Queries.Border.Contracts;

/// <summary>
/// Result for Border Flow Overview Dashboard
/// Contains aggregated data for entries, exits, irregular crossings, temporal analysis and rankings
/// </summary>
public class BorderFlowResult
{
    /// <summary>
    /// Summary with total entries, exits and irregular crossings
    /// </summary>
    public BorderFlowSummary Summary { get; set; }

    /// <summary>
    /// Time series data for line chart visualization
    /// </summary>
    public List<BorderFlowByDate> TimeSeriesData { get; set; }

    /// <summary>
    /// Ranking of countries by border activity
    /// </summary>
    public List<BorderFlowByCountry> CountryRanking { get; set; }

    /// <summary>
    /// Ranking of checkpoints by border activity
    /// </summary>
    public List<BorderFlowByCheckpoint> CheckpointRanking { get; set; }
}

/// <summary>
/// Summary DTO with aggregated totals (without PKs)
/// </summary>
public class BorderFlowSummary
{
    public int TotalEntries { get; set; }
    public int TotalExits { get; set; }
    public int TotalIrregularCrossings { get; set; }
    public int TotalActivities { get; set; }
}

/// <summary>
/// Time series DTO for line chart (without PKs)
/// </summary>
public class BorderFlowByDate
{
    public DateTime Date { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public int Day { get; set; }
    public string DayOfWeek { get; set; }
    public int Entries { get; set; }
    public int Exits { get; set; }
    public int IrregularCrossings { get; set; }
    public int TotalActivities { get; set; }
}

/// <summary>
/// Country ranking DTO (without PKs)
/// </summary>
public class BorderFlowByCountry
{
    public string CountryName { get; set; }
    public string CountryCode { get; set; }
    public int Entries { get; set; }
    public int Exits { get; set; }
    public int IrregularCrossings { get; set; }
    public int TotalActivities { get; set; }
}

/// <summary>
/// Checkpoint ranking DTO (without PKs)
/// </summary>
public class BorderFlowByCheckpoint
{
    public string CheckpointName { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public int Entries { get; set; }
    public int Exits { get; set; }
    public int IrregularCrossings { get; set; }
    public int TotalActivities { get; set; }
}
