using FluentAssertions;
using Frontex.Infrastructure.Jobs;
using Frontex.Infrastructure.Jobs.Contracts;
using Xunit;

namespace Frontex.Tests.Jobs;

/// <summary>
/// Unit tests for JobMappings extension methods
/// Tests the mapping from CSV records to entity dimension models
/// </summary>
public class JobMappingsTests
{
    [Fact]
    public void ToPassengerDimension_ShouldMapCorrectly()
    {
        // Arrange
        var record = CreateSampleRecord();

        // Act
        var result = record.ToPassengerDimension();

        // Assert
        result.Should().NotBeNull();
        result.PassportId.Should().Be(record.PassportId);
        result.FullName.Should().Be(record.FullName);
        result.Nationality.Should().Be(record.Nationality);
    }

    [Fact]
    public void ToDateDimension_ShouldMapCorrectly()
    {
        // Arrange
        var record = CreateSampleRecord();

        // Act
        var result = record.ToDateDimension();

        // Assert
        result.Should().NotBeNull();
        result.DateKey.Should().Be(record.DateKey);
        result.Date.Should().Be(record.Date);
        result.Year.Should().Be(record.Date.Year);
        result.Month.Should().Be(record.Date.Month);
        result.Day.Should().Be(record.Date.Day);
        result.DayOfWeek.Should().Be(record.Date.DayOfWeek.ToString());
    }

    [Fact]
    public void ToCountryDimension_ShouldMapCorrectly()
    {
        // Arrange
        var record = CreateSampleRecord();

        // Act
        var result = record.ToCountryDimension();

        // Assert
        result.Should().NotBeNull();
        result.CountryKey.Should().Be(record.CountryKey);
        result.CountryName.Should().Be(record.CountryName);
        result.CountryCode.Should().Be(record.CountryCode);
        result.IsSchengenArea.Should().BeTrue(); // Portugal is in Schengen Area
    }

    [Fact]
    public void ToCountryDimension_WithSchengenCountry_ShouldSetIsSchengenAreaTrue()
    {
        // Arrange
        var record = CreateSampleRecord();
        record.CountryCode = "FRA"; // France is in Schengen

        // Act
        var result = record.ToCountryDimension();

        // Assert
        result.IsSchengenArea.Should().BeTrue();
    }

    [Fact]
    public void ToCountryDimension_WithNonSchengenCountry_ShouldSetIsSchengenAreaFalse()
    {
        // Arrange
        var record = CreateSampleRecord();
        record.CountryCode = "USA"; // USA is not in Schengen

        // Act
        var result = record.ToCountryDimension();

        // Assert
        result.IsSchengenArea.Should().BeFalse();
    }

    [Fact]
    public void IsSchengenCountry_WithSchengenCountries_ShouldReturnTrue()
    {
        // Assert
        JobMappings.IsSchengenCountry("PRT").Should().BeTrue(); // Portugal
        JobMappings.IsSchengenCountry("ESP").Should().BeTrue(); // Spain
        JobMappings.IsSchengenCountry("FRA").Should().BeTrue(); // France
        JobMappings.IsSchengenCountry("DEU").Should().BeTrue(); // Germany
        JobMappings.IsSchengenCountry("ITA").Should().BeTrue(); // Italy
    }

    [Fact]
    public void IsSchengenCountry_WithNonSchengenCountries_ShouldReturnFalse()
    {
        // Assert
        JobMappings.IsSchengenCountry("USA").Should().BeFalse(); // USA
        JobMappings.IsSchengenCountry("GBR").Should().BeFalse(); // UK (post-Brexit)
        JobMappings.IsSchengenCountry("BRA").Should().BeFalse(); // Brazil
        JobMappings.IsSchengenCountry("JPN").Should().BeFalse(); // Japan
    }

    [Fact]
    public void ToCheckpointDimension_ShouldMapCorrectly()
    {
        // Arrange
        var record = CreateSampleRecord();

        // Act
        var result = record.ToCheckpointDimension();

        // Assert
        result.Should().NotBeNull();
        result.CheckpointKey.Should().Be(record.CheckpointKey);
        result.CheckpointName.Should().Be(record.CheckpointName);
    }

    [Fact]
    public void ToEventTypeDimension_ShouldMapCorrectly()
    {
        // Arrange
        var record = CreateSampleRecord();

        // Act
        var result = record.ToEventTypeDimension();

        // Assert
        result.Should().NotBeNull();
        result.EventTypeKey.Should().Be(record.EventTypeKey);
        result.EventTypeName.Should().Be(record.EventTypeName);
    }

    [Fact]
    public void ToFactBorderActivity_ShouldMapCorrectly()
    {
        // Arrange
        var record = CreateSampleRecord();
        int passengerId = 1;
        int countryId = 1;
        int checkpointId = 1;
        int eventTypeId = 1;

        // Act
        var result = record.ToFactBorderActivity(passengerId, countryId, checkpointId, eventTypeId);

        // Assert
        result.Should().NotBeNull();
        result.SourceActivityId.Should().Be(record.ActivityId); // Original CSV ActivityId stored for reference
        result.PassengerId.Should().Be(passengerId);
        result.DateKey.Should().Be(record.DateKey);
        result.CountryId.Should().Be(countryId);
        result.CheckpointId.Should().Be(checkpointId);
        result.EventTypeId.Should().Be(eventTypeId);
        result.Quantity.Should().Be(record.Quantity);
    }

    [Fact]
    public void ToAllDimensions_ShouldMapAllDimensionsCorrectly()
    {
        // Arrange
        var record = CreateSampleRecord();

        // Act
        var result = record.ToAllDimensions();

        // Assert
        result.Passenger.Should().NotBeNull();
        result.Date.Should().NotBeNull();
        result.Country.Should().NotBeNull();
        result.Checkpoint.Should().NotBeNull();
        result.EventType.Should().NotBeNull();

        // Verify business keys are mapped correctly
        result.Passenger.PassportId.Should().Be(record.PassportId);
        result.Date.DateKey.Should().Be(record.DateKey);
        result.Country.CountryKey.Should().Be(record.CountryKey);
        result.Checkpoint.CheckpointKey.Should().Be(record.CheckpointKey);
        result.EventType.EventTypeKey.Should().Be(record.EventTypeKey);
    }

    [Fact]
    public void ToAllDimensions_WithIrregularCrossing_ShouldMapCorrectly()
    {
        // Arrange
        var record = new BorderFlowAnalyticsRecord
        {
            ActivityId = 1003,
            PassportId = "P3456789",
            FullName = "Ana Silva",
            DateKey = 20251102,
            Date = new DateTime(2025, 11, 2),
            Year = 2025,
            Month = 11,
            Day = 2,
            DayOfWeek = "Sunday",
            Nationality = "PRT",
            CountryKey = 1,
            CountryName = "Portugal",
            CountryCode = "PRT",
            CheckpointKey = 1,
            CheckpointName = "Checkpoint Alpha",
            Location = "Porto",
            EventTypeKey = 3,
            EventTypeName = "Irregular Crossing",
            Quantity = 1
        };

        // Act
        var result = record.ToAllDimensions();

        // Assert
        result.EventType.EventTypeName.Should().Be("Irregular Crossing");
        result.EventType.EventTypeKey.Should().Be(3);
    }

    private BorderFlowAnalyticsRecord CreateSampleRecord()
    {
        return new BorderFlowAnalyticsRecord
        {
            ActivityId = 1001,
            PassportId = "P1234567",
            FullName = "John Doe",
            DateKey = 20251101,
            Date = new DateTime(2025, 11, 1),
            Year = 2025,
            Month = 11,
            Day = 1,
            DayOfWeek = "Saturday",
            Nationality = "USA",
            CountryKey = 1,
            CountryName = "Portugal",
            CountryCode = "PRT",
            CheckpointKey = 1,
            CheckpointName = "Checkpoint Alpha",
            Location = "Porto",
            EventTypeKey = 1,
            EventTypeName = "Entry",
            Quantity = 1
        };
    }
}
