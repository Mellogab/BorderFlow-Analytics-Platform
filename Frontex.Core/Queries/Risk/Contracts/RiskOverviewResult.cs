namespace Frontex.Core.Queries.Risk.Contracts;

/// <summary>
/// Result for Risk Overview Dashboard
/// Contains aggregated data for risk events, risk score and distribution by type and country
/// </summary>
public class RiskOverviewResult
{
    /// <summary>
    /// Summary with total events and risk score indicator
    /// </summary>
    public RiskSummary Summary { get; set; }

    /// <summary>
    /// Distribution of events by type
    /// </summary>
    public List<RiskByEventType> EventsByType { get; set; }

    /// <summary>
    /// Distribution of risk events by country (for map or table visualization)
    /// </summary>
    public List<RiskByCountry> RiskByCountry { get; set; }
}

/// <summary>
/// Risk summary DTO with aggregated totals (without PKs)
/// </summary>
public class RiskSummary
{
    /// <summary>
    /// Total number of risk-related events
    /// </summary>
    public int TotalRiskEvents { get; set; }

    /// <summary>
    /// Total number of irregular crossings
    /// </summary>
    public int TotalIrregularCrossings { get; set; }

    /// <summary>
    /// Overall risk score indicator (0-100 scale)
    /// Calculated based on severity and quantity of risk events
    /// </summary>
    public decimal RiskScore { get; set; }

    /// <summary>
    /// Risk level classification: Low, Medium, High, Critical
    /// </summary>
    public string RiskLevel { get; set; }
}

/// <summary>
/// Risk events by type DTO (without PKs)
/// </summary>
public class RiskByEventType
{
    public string EventTypeName { get; set; }
    public int EventCount { get; set; }
    public decimal Percentage { get; set; }
}

/// <summary>
/// Risk events by country DTO for map/table visualization (without PKs)
/// </summary>
public class RiskByCountry
{
    public string CountryName { get; set; }
    public string CountryCode { get; set; }
    public int RiskEvents { get; set; }
    public int IrregularCrossings { get; set; }
    public int TotalRiskActivities { get; set; }
    public decimal CountryRiskScore { get; set; }
}
