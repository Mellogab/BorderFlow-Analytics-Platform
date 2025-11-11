using CsvHelper;
using CsvHelper.Configuration;
using FluentAssertions;
using Frontex.Infrastructure.Jobs.Contracts;
using System.Globalization;
using Xunit;

namespace Frontex.Tests.Jobs;

/// <summary>
/// Unit tests for CSV parsing functionality
/// Tests the ability to parse BorderControl CSV files with various formats
/// </summary>
public class CsvParsingTests
{
    [Fact]
    public void MapDataFromString_WithValidCsv_ShouldParseCorrectly()
    {
        // Arrange
        var csvContent = @"""ActivityId,PassportId,FullName,DateKey,Date,Year,Month,Day,DayOfWeek,Nationality,CountryKey,CountryName,CountryCode,CheckpointKey,CheckpointName,Location,EventTypeKey,EventTypeName,Quantity""
""1001,P1234567,John Doe,20251101,2025-11-01,2025,11,1,Saturday,USA,1,Portugal,PRT,1,Checkpoint Alpha,Porto,1,Entry,1""
""1002,P2345678,Maria Silva,20251101,2025-11-01,2025,11,1,Saturday,BRA,2,Spain,ESP,2,Checkpoint Bravo,Madrid,2,Exit,1""";

        // Act
        var result = ParseCsvContent(csvContent);

        // Assert
        result.Should().NotBeNull();
        result.Should().HaveCount(2);

        var firstRecord = result.First();
        firstRecord.ActivityId.Should().Be(1001);
        firstRecord.PassportId.Should().Be("P1234567");
        firstRecord.FullName.Should().Be("John Doe");
        firstRecord.DateKey.Should().Be(20251101);
        firstRecord.Date.Should().Be(new DateTime(2025, 11, 1));
        firstRecord.Year.Should().Be(2025);
        firstRecord.Month.Should().Be(11);
        firstRecord.Day.Should().Be(1);
        firstRecord.DayOfWeek.Should().Be("Saturday");
        firstRecord.Nationality.Should().Be("USA");
        firstRecord.CountryKey.Should().Be(1);
        firstRecord.CountryName.Should().Be("Portugal");
        firstRecord.CountryCode.Should().Be("PRT");
        firstRecord.CheckpointKey.Should().Be(1);
        firstRecord.CheckpointName.Should().Be("Checkpoint Alpha");
        firstRecord.Location.Should().Be("Porto");
        firstRecord.EventTypeKey.Should().Be(1);
        firstRecord.EventTypeName.Should().Be("Entry");
        firstRecord.Quantity.Should().Be(1);
    }

    [Fact]
    public void MapDataFromString_WithIrregularCrossing_ShouldParseCorrectly()
    {
        // Arrange
        var csvContent = @"""ActivityId,PassportId,FullName,DateKey,Date,Year,Month,Day,DayOfWeek,Nationality,CountryKey,CountryName,CountryCode,CheckpointKey,CheckpointName,Location,EventTypeKey,EventTypeName,Quantity""
""1003,P3456789,Ana Silva,20251102,2025-11-02,2025,11,2,Sunday,PRT,1,Portugal,PRT,1,Checkpoint Alpha,Porto,3,Irregular Crossing,1""";

        // Act
        var result = ParseCsvContent(csvContent);

        // Assert
        result.Should().HaveCount(1);
        var record = result.First();
        record.EventTypeName.Should().Be("Irregular Crossing");
        record.EventTypeKey.Should().Be(3);
    }

    [Fact]
    public void MapDataFromString_WithRiskEvent_ShouldParseCorrectly()
    {
        // Arrange
        var csvContent = @"""ActivityId,PassportId,FullName,DateKey,Date,Year,Month,Day,DayOfWeek,Nationality,CountryKey,CountryName,CountryCode,CheckpointKey,CheckpointName,Location,EventTypeKey,EventTypeName,Quantity""
""1005,P2345678,Maria Silva,20251103,2025-11-03,2025,11,3,Monday,BRA,4,Germany,DEU,4,Checkpoint Delta,Berlin,4,Risk Event,2""";

        // Act
        var result = ParseCsvContent(csvContent);

        // Assert
        result.Should().HaveCount(1);
        var record = result.First();
        record.EventTypeName.Should().Be("Risk Event");
        record.EventTypeKey.Should().Be(4);
        record.Quantity.Should().Be(2);
    }

    [Fact]
    public void MapDataFromString_WithMultipleRecords_ShouldParseAll()
    {
        // Arrange
        var csvContent = @"""ActivityId,PassportId,FullName,DateKey,Date,Year,Month,Day,DayOfWeek,Nationality,CountryKey,CountryName,CountryCode,CheckpointKey,CheckpointName,Location,EventTypeKey,EventTypeName,Quantity""
""1001,P1234567,John Doe,20251101,2025-11-01,2025,11,1,Saturday,USA,1,Portugal,PRT,1,Checkpoint Alpha,Porto,1,Entry,1""
""1002,P2345678,Maria Silva,20251101,2025-11-01,2025,11,1,Saturday,BRA,2,Spain,ESP,2,Checkpoint Bravo,Madrid,2,Exit,1""
""1003,P3456789,Ana Silva,20251102,2025-11-02,2025,11,2,Sunday,PRT,1,Portugal,PRT,1,Checkpoint Alpha,Porto,3,Irregular Crossing,1""
""1004,P1234567,John Doe,20251103,2025-11-03,2025,11,3,Monday,USA,3,France,FRA,3,Checkpoint Charlie,Paris,1,Entry,1""
""1005,P2345678,Maria Silva,20251103,2025-11-03,2025,11,3,Monday,BRA,4,Germany,DEU,4,Checkpoint Delta,Berlin,4,Risk Event,2""";

        // Act
        var result = ParseCsvContent(csvContent);

        // Assert
        result.Should().HaveCount(5);
        result.Select(r => r.ActivityId).Should().BeInAscendingOrder();
    }

    [Fact]
    public void MapDataFromString_WithEmptyContent_ShouldReturnEmpty()
    {
        // Arrange
        var csvContent = @"""ActivityId,PassportId,FullName,DateKey,Date,Year,Month,Day,DayOfWeek,Nationality,CountryKey,CountryName,CountryCode,CheckpointKey,CheckpointName,Location,EventTypeKey,EventTypeName,Quantity""";

        // Act
        var result = ParseCsvContent(csvContent);

        // Assert
        result.Should().BeEmpty();
    }

    /// <summary>
    /// Helper method that replicates the CSV parsing logic from the job
    /// This allows us to test the parsing without making the job method public
    /// </summary>
    private IReadOnlyCollection<BorderFlowAnalyticsRecord> ParseCsvContent(string content)
    {
        // Clean the content - remove quotes from the beginning and end of each line
        var lines = content.Split(new[] { Environment.NewLine, "\n", "\r\n" }, StringSplitOptions.RemoveEmptyEntries);
        var cleanedLines = lines.Select(line => line.Trim('"')).ToList();
        var cleanedContent = string.Join(Environment.NewLine, cleanedLines);

        // Configure CsvHelper
        var configuration = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = true,
            MissingFieldFound = null,
            HeaderValidated = null,
            TrimOptions = CsvHelper.Configuration.TrimOptions.Trim,
            BadDataFound = null
        };

        using var reader = new CsvReader(new StringReader(cleanedContent), configuration);
        var records = reader.GetRecords<BorderFlowAnalyticsRecord>().ToList();

        return records;
    }
}
