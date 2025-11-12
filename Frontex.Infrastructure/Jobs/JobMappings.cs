using Frontex.Infrastructure.EntityFramework.Entities;
using Frontex.Infrastructure.Jobs.Contracts;

namespace Frontex.Infrastructure.Jobs;

public static class JobMappings
{
    private static readonly HashSet<string> SchengenCountryCodes = new(StringComparer.OrdinalIgnoreCase)
    {
        "AUT", "BEL", "DNK", "FIN", "FRA", "DEU", "GRC", "ISL", "ITA", "LUX",
        "NLD", "NOR", "PRT", "ESP", "SWE",
        "CZE", "EST", "HUN", "LVA", "LTU", "MLT", "POL", "SVK", "SVN",
        "CHE", "LIE",
        "HRV", "BGR", "ROU"
    };

    public static bool IsSchengenCountry(string countryCode)
    {
        return SchengenCountryCodes.Contains(countryCode);
    }
    public static PassengerDimension ToPassengerDimension(this BorderFlowAnalyticsRecord record)
    {
        return new PassengerDimension
        {
            PassportId = record.PassportId,
            FullName = record.FullName,
            Nationality = record.Nationality
        };
    }

    public static DateDimension ToDateDimension(this BorderFlowAnalyticsRecord record)
    {
        return new DateDimension
        {
            DateKey = record.DateKey,
            Date = record.Date,
            Year = record.Date.Year,
            Month = record.Date.Month,
            Day = record.Date.Day,
            DayOfWeek = record.Date.DayOfWeek.ToString()
        };
    }

    public static CountryDimension ToCountryDimension(this BorderFlowAnalyticsRecord record)
    {
        return new CountryDimension
        {
            CountryKey = record.CountryKey,
            CountryName = record.CountryName,
            CountryCode = record.CountryCode,
            IsSchengenArea = IsSchengenCountry(record.CountryCode)
        };
    }

    public static CheckpointDimension ToCheckpointDimension(this BorderFlowAnalyticsRecord record)
    {
        return new CheckpointDimension
        {
            CheckpointKey = record.CheckpointKey,
            CheckpointName = record.CheckpointName,
            //Location = record.Location
        };
    }

    public static EventTypeDimension ToEventTypeDimension(this BorderFlowAnalyticsRecord record)
    {
        return new EventTypeDimension
        {
            EventTypeKey = record.EventTypeKey,
            EventTypeName = record.EventTypeName
        };
    }

    public static FactBorderActivity ToFactBorderActivity(this BorderFlowAnalyticsRecord record, int passengerId, int countryId, int checkpointId, int eventTypeId)
    {
        return new FactBorderActivity
        {
            SourceActivityId = record.ActivityId,
            PassengerId = passengerId,
            DateKey = record.DateKey,
            CountryId = countryId,
            CheckpointId = checkpointId,
            EventTypeId = eventTypeId,
            Quantity = record.Quantity
        };
    }

    public static (PassengerDimension Passenger, DateDimension Date, CountryDimension Country,
                  CheckpointDimension Checkpoint, EventTypeDimension EventType)
        ToAllDimensions(this BorderFlowAnalyticsRecord record)
    {
        return (record.ToPassengerDimension(),
                record.ToDateDimension(),
                record.ToCountryDimension(),
                record.ToCheckpointDimension(),
                record.ToEventTypeDimension());
    }
}
