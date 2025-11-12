using FluentAssertions;
using Frontex.Core.Queries.Border;
using Frontex.Core.Queries.Border.Contracts;
using Frontex.Infrastructure.EntityFramework;
using Frontex.Infrastructure.EntityFramework.Entities;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace Frontex.Tests.Queries;

/// <summary>
/// Unit tests for irregular crossing detection with Schengen Area logic
/// Tests verify that Schengen Area is treated as a single border control zone
/// </summary>
public class IrregularCrossingSchengenTests : IDisposable
{
    private readonly FrontexDbContext _dbContext;
    private readonly GetBorderFlowOverviewQueryHandler _handler;

    public IrregularCrossingSchengenTests()
    {
        var options = new DbContextOptionsBuilder<FrontexDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;

        _dbContext = new FrontexDbContext(options);
        _handler = new GetBorderFlowOverviewQueryHandler(_dbContext);
    }

    [Fact]
    public async Task SchengenArea_EntryInPortugalExitInFrance_ShouldNotBeIrregular()
    {
        // Arrange - Passenger enters in Portugal (Schengen) and exits in France (Schengen)
        // This should be considered REGULAR because both are in the same Schengen Area
        var portugal = CreateCountry(1, "Portugal", "PRT", isSchengen: true);
        var france = CreateCountry(2, "France", "FRA", isSchengen: true);
        var passenger = CreatePassenger(1, "P1234567", "John Doe", "USA");
        var entryEvent = CreateEventType(1, "Entry");
        var exitEvent = CreateEventType(2, "Exit");
        var checkpoint1 = CreateCheckpoint(1, "Porto Airport");
        var checkpoint2 = CreateCheckpoint(2, "Paris CDG");
        var date1 = CreateDate(20251101, new DateTime(2025, 11, 1));
        var date2 = CreateDate(20251105, new DateTime(2025, 11, 5));

        _dbContext.CountryDimensions.AddRange(portugal, france);
        _dbContext.PassengerDimensions.Add(passenger);
        _dbContext.EventTypeDimensions.AddRange(entryEvent, exitEvent);
        _dbContext.CheckpointDimensions.AddRange(checkpoint1, checkpoint2);
        _dbContext.DateDimensions.AddRange(date1, date2);
        await _dbContext.SaveChangesAsync();

        // Entry in Portugal
        var activity1 = CreateActivity(1, passenger.PassengerId, date1.DateKey, portugal.CountryId,
            checkpoint1.CheckpointId, entryEvent.EventTypeId, 1001);

        // Exit in France (different Schengen country)
        var activity2 = CreateActivity(2, passenger.PassengerId, date2.DateKey, france.CountryId,
            checkpoint2.CheckpointId, exitEvent.EventTypeId, 1002);

        _dbContext.FactBorderActivities.AddRange(activity1, activity2);
        await _dbContext.SaveChangesAsync();

        // Act
        var result = await _handler.HandleAsync(new GetBorderFlowOverviewQuery(), CancellationToken.None);

        // Assert
        result.Summary.TotalIrregularCrossings.Should().Be(0,
            "Entry in Portugal and Exit in France should be regular as both are Schengen countries");
    }

    [Fact]
    public async Task SchengenArea_EntryInSpainExitInGermany_ShouldNotBeIrregular()
    {
        // Arrange - Entry in Spain, Exit in Germany (both Schengen)
        var spain = CreateCountry(1, "Spain", "ESP", isSchengen: true);
        var germany = CreateCountry(2, "Germany", "DEU", isSchengen: true);
        var passenger = CreatePassenger(1, "P2345678", "Maria Silva", "BRA");
        var entryEvent = CreateEventType(1, "Entry");
        var exitEvent = CreateEventType(2, "Exit");
        var checkpoint1 = CreateCheckpoint(1, "Madrid Airport");
        var checkpoint2 = CreateCheckpoint(2, "Berlin Airport");
        var date1 = CreateDate(20251101, new DateTime(2025, 11, 1));
        var date2 = CreateDate(20251110, new DateTime(2025, 11, 10));

        _dbContext.CountryDimensions.AddRange(spain, germany);
        _dbContext.PassengerDimensions.Add(passenger);
        _dbContext.EventTypeDimensions.AddRange(entryEvent, exitEvent);
        _dbContext.CheckpointDimensions.AddRange(checkpoint1, checkpoint2);
        _dbContext.DateDimensions.AddRange(date1, date2);
        await _dbContext.SaveChangesAsync();

        var activity1 = CreateActivity(1, passenger.PassengerId, date1.DateKey, spain.CountryId,
            checkpoint1.CheckpointId, entryEvent.EventTypeId, 1001);
        var activity2 = CreateActivity(2, passenger.PassengerId, date2.DateKey, germany.CountryId,
            checkpoint2.CheckpointId, exitEvent.EventTypeId, 1002);

        _dbContext.FactBorderActivities.AddRange(activity1, activity2);
        await _dbContext.SaveChangesAsync();

        // Act
        var result = await _handler.HandleAsync(new GetBorderFlowOverviewQuery(), CancellationToken.None);

        // Assert
        result.Summary.TotalIrregularCrossings.Should().Be(0);
    }

    [Fact]
    public async Task NonSchengen_EntryInUKExitInUSA_ShouldBeIrregular()
    {
        // Arrange - Entry in UK without Exit, then Exit in USA without Entry
        // These are different non-Schengen countries, so each should be treated separately
        var uk = CreateCountry(1, "United Kingdom", "GBR", isSchengen: false);
        var usa = CreateCountry(2, "United States", "USA", isSchengen: false);
        var passenger = CreatePassenger(1, "P3456789", "Emma Johnson", "CAN");
        var entryEvent = CreateEventType(1, "Entry");
        var exitEvent = CreateEventType(2, "Exit");
        var checkpoint1 = CreateCheckpoint(1, "London Heathrow");
        var checkpoint2 = CreateCheckpoint(2, "JFK Airport");
        var date1 = CreateDate(20251101, new DateTime(2025, 11, 1));
        var date2 = CreateDate(20251105, new DateTime(2025, 11, 5));

        _dbContext.CountryDimensions.AddRange(uk, usa);
        _dbContext.PassengerDimensions.Add(passenger);
        _dbContext.EventTypeDimensions.AddRange(entryEvent, exitEvent);
        _dbContext.CheckpointDimensions.AddRange(checkpoint1, checkpoint2);
        _dbContext.DateDimensions.AddRange(date1, date2);
        await _dbContext.SaveChangesAsync();

        var activity1 = CreateActivity(1, passenger.PassengerId, date1.DateKey, uk.CountryId,
            checkpoint1.CheckpointId, entryEvent.EventTypeId, 1001);
        var activity2 = CreateActivity(2, passenger.PassengerId, date2.DateKey, usa.CountryId,
            checkpoint2.CheckpointId, exitEvent.EventTypeId, 1002);

        _dbContext.FactBorderActivities.AddRange(activity1, activity2);
        await _dbContext.SaveChangesAsync();

        // Act
        var result = await _handler.HandleAsync(new GetBorderFlowOverviewQuery(), CancellationToken.None);

        // Assert
        result.Summary.TotalIrregularCrossings.Should().Be(2,
            "Entry in UK without Exit + Exit in USA without Entry = 2 irregularities");
    }

    [Fact]
    public async Task MixedScenario_SchengenAndNonSchengen_ShouldCalculateCorrectly()
    {
        // Arrange - Entry in Schengen without Exit creates irregularity
        var portugal = CreateCountry(1, "Portugal", "PRT", isSchengen: true);
        var france = CreateCountry(2, "France", "FRA", isSchengen: true);
        var uk = CreateCountry(3, "United Kingdom", "GBR", isSchengen: false);

        var passenger = CreatePassenger(1, "P4567890", "Pierre Dubois", "FRA");
        var entryEvent = CreateEventType(1, "Entry");
        var exitEvent = CreateEventType(2, "Exit");
        var checkpoint1 = CreateCheckpoint(1, "Porto Airport");
        var checkpoint2 = CreateCheckpoint(2, "London Heathrow");

        var date1 = CreateDate(20251101, new DateTime(2025, 11, 1));
        var date2 = CreateDate(20251105, new DateTime(2025, 11, 5));
        var date3 = CreateDate(20251108, new DateTime(2025, 11, 8));

        _dbContext.CountryDimensions.AddRange(portugal, france, uk);
        _dbContext.PassengerDimensions.Add(passenger);
        _dbContext.EventTypeDimensions.AddRange(entryEvent, exitEvent);
        _dbContext.CheckpointDimensions.AddRange(checkpoint1, checkpoint2);
        _dbContext.DateDimensions.AddRange(date1, date2, date3);
        await _dbContext.SaveChangesAsync();

        // Entry Portugal (Schengen) - no corresponding exit
        var activity1 = CreateActivity(1, passenger.PassengerId, date1.DateKey, portugal.CountryId,
            checkpoint1.CheckpointId, entryEvent.EventTypeId, 1001);

        // Entry UK (non-Schengen)
        var activity2 = CreateActivity(2, passenger.PassengerId, date2.DateKey, uk.CountryId,
            checkpoint2.CheckpointId, entryEvent.EventTypeId, 1002);

        // Exit UK (non-Schengen)
        var activity3 = CreateActivity(3, passenger.PassengerId, date3.DateKey, uk.CountryId,
            checkpoint2.CheckpointId, exitEvent.EventTypeId, 1003);

        _dbContext.FactBorderActivities.AddRange(activity1, activity2, activity3);
        await _dbContext.SaveChangesAsync();

        // Act
        var result = await _handler.HandleAsync(new GetBorderFlowOverviewQuery(), CancellationToken.None);

        // Assert
        // Expected: 1 irregular (Entry in Schengen without Exit)
        result.Summary.TotalIrregularCrossings.Should().Be(1,
            "Entry in Portugal (Schengen) without Exit should be irregular");
    }

    [Fact]
    public async Task SchengenArea_MultipleEntriesAndExitsInDifferentCountries_ShouldNotBeIrregular()
    {
        // Arrange - Passenger travels through multiple Schengen countries
        var portugal = CreateCountry(1, "Portugal", "PRT", isSchengen: true);
        var spain = CreateCountry(2, "Spain", "ESP", isSchengen: true);
        var france = CreateCountry(3, "France", "FRA", isSchengen: true);

        var passenger = CreatePassenger(1, "P5678901", "Tourist Traveler", "USA");
        var entryEvent = CreateEventType(1, "Entry");
        var exitEvent = CreateEventType(2, "Exit");
        var checkpoint1 = CreateCheckpoint(1, "Porto Airport");
        var checkpoint2 = CreateCheckpoint(2, "Paris CDG");

        var date1 = CreateDate(20251101, new DateTime(2025, 11, 1));
        var date2 = CreateDate(20251110, new DateTime(2025, 11, 10));

        _dbContext.CountryDimensions.AddRange(portugal, spain, france);
        _dbContext.PassengerDimensions.Add(passenger);
        _dbContext.EventTypeDimensions.AddRange(entryEvent, exitEvent);
        _dbContext.CheckpointDimensions.AddRange(checkpoint1, checkpoint2);
        _dbContext.DateDimensions.AddRange(date1, date2);
        await _dbContext.SaveChangesAsync();

        // Entry in Portugal
        var activity1 = CreateActivity(1, passenger.PassengerId, date1.DateKey, portugal.CountryId,
            checkpoint1.CheckpointId, entryEvent.EventTypeId, 1001);

        // Exit in France
        var activity2 = CreateActivity(2, passenger.PassengerId, date2.DateKey, france.CountryId,
            checkpoint2.CheckpointId, exitEvent.EventTypeId, 1002);

        _dbContext.FactBorderActivities.AddRange(activity1, activity2);
        await _dbContext.SaveChangesAsync();

        // Act
        var result = await _handler.HandleAsync(new GetBorderFlowOverviewQuery(), CancellationToken.None);

        // Assert
        result.Summary.TotalIrregularCrossings.Should().Be(0,
            "Tourist entering Portugal and exiting France should be regular (both Schengen)");
    }

    // Helper methods to create test entities
    private CountryDimension CreateCountry(int countryId, string name, string code, bool isSchengen)
        => new() { CountryId = countryId, CountryKey = countryId, CountryName = name, CountryCode = code, IsSchengenArea = isSchengen };

    private PassengerDimension CreatePassenger(int id, string passportId, string name, string nationality)
        => new() { PassengerId = id, PassportId = passportId, FullName = name, Nationality = nationality };

    private EventTypeDimension CreateEventType(int id, string name)
        => new() { EventTypeId = id, EventTypeKey = id, EventTypeName = name };

    private CheckpointDimension CreateCheckpoint(int id, string name)
        => new() { CheckpointId = id, CheckpointKey = id, CheckpointName = name };

    private DateDimension CreateDate(int dateKey, DateTime date)
        => new() { DateKey = dateKey, Date = date, Year = date.Year, Month = date.Month, Day = date.Day, DayOfWeek = date.DayOfWeek.ToString() };

    private FactBorderActivity CreateActivity(int activityId, int passengerId, int dateKey, int countryId,
        int checkpointId, int eventTypeId, int sourceActivityId)
        => new()
        {
            ActivityId = activityId,
            PassengerId = passengerId,
            DateKey = dateKey,
            CountryId = countryId,
            CheckpointId = checkpointId,
            EventTypeId = eventTypeId,
            SourceActivityId = sourceActivityId,
            Quantity = 1
        };

    public void Dispose()
    {
        _dbContext?.Dispose();
    }
}
