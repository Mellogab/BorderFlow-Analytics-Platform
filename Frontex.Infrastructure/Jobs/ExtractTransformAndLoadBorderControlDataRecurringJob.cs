using CsvHelper;
using CsvHelper.Configuration;
using Frontex.Infrastructure.EntityFramework;
using Frontex.Infrastructure.EntityFramework.Entities;
using Frontex.Infrastructure.Interfaces;
using Frontex.Infrastructure.Jobs.Contracts;
using Hangfire;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using System.Globalization;

namespace Frontex.Infrastructure.Jobs;

public class ExtractTransformAndLoadBorderControlDataRecurringJob(
    ILogger<ExtractTransformAndLoadBorderControlDataRecurringJob> logger,
    IServiceProvider serviceProvider,
    FrontexDbContext dbContext) : IExtractTransformAndLoadBorderControlDataRecurringJob
{

    const string FolderName = "BorderControlDataSource";
    const string FileName = "BorderControl_2025.csv";
    
    [AutomaticRetry(Attempts = 2)]
    [DisableConcurrentExecution(30)]
    public async Task HandleAsync()
    {
        logger.LogInformation("Starting ExtractTransformAndLoadBorderControlDataRecurringJob...");

        try
        {
            logger.LogInformation("About to read CSV content...");
            var csvContent = await ReadCsvContentAsync();
            logger.LogInformation("CSV content read successfully.");

            if (string.IsNullOrEmpty(csvContent))
            {
                logger.LogInformation("CSV content is empty. No data to process.");
                return;
            }

            logger.LogInformation("About to map data from CSV...");
            var borderControlRecords = MapDataFromString(csvContent);
            logger.LogInformation("Data mapped successfully. Total records: {RecordCount}", borderControlRecords.Count);

            const int batchSize = 100;
            var totalProcessed = 0;

            //on a real application, its a must have using transaction here, to ensure data integrity and consistency
            for (int i = 0; i < borderControlRecords.Count; i += batchSize)
            {
                var batch = borderControlRecords.Skip(i).Take(batchSize).ToList();

                // Step 1: Load existing dimensions into memory cache for this batch
                var passportIds = batch.Select(r => r.PassportId).Distinct().ToList();
                var dateKeys = batch.Select(r => r.DateKey).Distinct().ToList();
                var countryKeys = batch.Select(r => r.CountryKey).Distinct().ToList();
                var checkpointKeys = batch.Select(r => r.CheckpointKey).Distinct().ToList();
                var eventTypeKeys = batch.Select(r => r.EventTypeKey).Distinct().ToList();

                var existingPassengers = await dbContext.PassengerDimensions
                    .Where(p => passportIds.Contains(p.PassportId))
                    .ToDictionaryAsync(p => p.PassportId, p => p.PassengerId);

                var existingDates = await dbContext.DateDimensions
                    .Where(d => dateKeys.Contains(d.DateKey))
                    .ToDictionaryAsync(d => d.DateKey, d => d.DateKey);

                var existingCountries = await dbContext.CountryDimensions
                    .Where(c => countryKeys.Contains(c.CountryKey))
                    .ToDictionaryAsync(c => c.CountryKey, c => c.CountryId);

                var existingCheckpoints = await dbContext.CheckpointDimensions
                    .Where(c => checkpointKeys.Contains(c.CheckpointKey))
                    .ToDictionaryAsync(c => c.CheckpointKey, c => c.CheckpointId);

                var existingEventTypes = await dbContext.EventTypeDimensions
                    .Where(e => eventTypeKeys.Contains(e.EventTypeKey))
                    .ToDictionaryAsync(e => e.EventTypeKey, e => e.EventTypeId);

                // Step 2: Create new dimensions that don't exist yet
                var newPassengers = new Dictionary<string, PassengerDimension>();
                var newCountries = new Dictionary<int, CountryDimension>();
                var newCheckpoints = new Dictionary<int, CheckpointDimension>();
                var newEventTypes = new Dictionary<int, EventTypeDimension>();

                foreach (var record in batch)
                {
                    var dimensions = record.ToAllDimensions();

                    // Add new passengers
                    if (!existingPassengers.ContainsKey(record.PassportId) && !newPassengers.ContainsKey(record.PassportId))
                    {
                        newPassengers[record.PassportId] = dimensions.Passenger;
                        dbContext.PassengerDimensions.Add(dimensions.Passenger);
                    }

                    // Add new dates
                    if (!existingDates.ContainsKey(record.DateKey))
                    {
                        existingDates[record.DateKey] = record.DateKey;
                        dbContext.DateDimensions.Add(dimensions.Date);
                    }

                    // Add new countries
                    if (!existingCountries.ContainsKey(record.CountryKey) && !newCountries.ContainsKey(record.CountryKey))
                    {
                        newCountries[record.CountryKey] = dimensions.Country;
                        dbContext.CountryDimensions.Add(dimensions.Country);
                    }

                    // Add new checkpoints
                    if (!existingCheckpoints.ContainsKey(record.CheckpointKey) && !newCheckpoints.ContainsKey(record.CheckpointKey))
                    {
                        newCheckpoints[record.CheckpointKey] = dimensions.Checkpoint;
                        dbContext.CheckpointDimensions.Add(dimensions.Checkpoint);
                    }

                    // Add new event types
                    if (!existingEventTypes.ContainsKey(record.EventTypeKey) && !newEventTypes.ContainsKey(record.EventTypeKey))
                    {
                        newEventTypes[record.EventTypeKey] = dimensions.EventType;
                        dbContext.EventTypeDimensions.Add(dimensions.EventType);
                    }
                }

                // Save new dimensions to get auto-generated IDs
                await dbContext.SaveChangesAsync();
                logger.LogInformation("Created {PassengerCount} passengers, {CountryCount} countries, {CheckpointCount} checkpoints, {EventTypeCount} event types",
                    newPassengers.Count, newCountries.Count, newCheckpoints.Count, newEventTypes.Count);

                // Update caches with newly created IDs
                foreach (var kvp in newPassengers)
                    existingPassengers[kvp.Key] = kvp.Value.PassengerId;
                foreach (var kvp in newCountries)
                    existingCountries[kvp.Key] = kvp.Value.CountryId;
                foreach (var kvp in newCheckpoints)
                    existingCheckpoints[kvp.Key] = kvp.Value.CheckpointId;
                foreach (var kvp in newEventTypes)
                    existingEventTypes[kvp.Key] = kvp.Value.EventTypeId;

                // Step 3: Create all Facts with correct foreign keys
                foreach (var record in batch)
                {
                    var fact = record.ToFactBorderActivity(
                        existingPassengers[record.PassportId],
                        existingCountries[record.CountryKey],
                        existingCheckpoints[record.CheckpointKey],
                        existingEventTypes[record.EventTypeKey]
                    );
                    dbContext.FactBorderActivities.Add(fact);
                }

                // Save facts
                await dbContext.SaveChangesAsync();
                totalProcessed += batch.Count;

                // Clear the ChangeTracker to free up memory and avoid tracking issues
                dbContext.ChangeTracker.Clear();

                logger.LogInformation("Processed {Processed} of {Total} records", totalProcessed, borderControlRecords.Count);
            }

            logger.LogInformation("All data saved successfully. Total records: {Total}", totalProcessed);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error processing border control data job");
            throw;
        }
    }

    /// <summary>
    /// Reads the content of the CSV file from the BorderControlDataSource folder
    /// </summary>
    /// <returns>The CSV file content as a string</returns>
    private async Task<string> ReadCsvContentAsync()
    {
        // Get the application's current directory
        var currentDirectory = Directory.GetCurrentDirectory();
        logger.LogInformation("Application directory: {CurrentDirectory}", currentDirectory);

        // Navigate up one level to reach the solution root directory
        var solutionRootDirectory = Directory.GetParent(currentDirectory)?.FullName
            ?? throw new DirectoryNotFoundException("Could not find parent directory of application");

        logger.LogInformation("Solution root directory: {SolutionRootDirectory}", solutionRootDirectory);

        var csvFilePath = Path.Combine(solutionRootDirectory, FolderName, FileName);
        logger.LogInformation("CSV file path: {FilePath}", csvFilePath);

        if (!File.Exists(csvFilePath))
        {
            logger.LogError("CSV file not found at path: {FilePath}", csvFilePath);
            throw new FileNotFoundException($"CSV file not found at path: {csvFilePath}");
        }

        logger.LogInformation("Reading CSV file from: {FilePath}", csvFilePath);
        var content = await File.ReadAllTextAsync(csvFilePath).ConfigureAwait(false);
        logger.LogInformation("CSV file read successfully. Content length: {Length} characters", content.Length);

        return content;
    }

    /// <summary>
    /// Maps CSV content to BorderFlowAnalyticsRecord objects
    /// </summary>
    /// <param name="content">CSV content as string</param>
    /// <returns>Collection of BorderFlowAnalyticsRecord</returns>
    private IReadOnlyCollection<BorderFlowAnalyticsRecord> MapDataFromString(string content)
    {
        try
        {
            // Clean the content - remove quotes from the beginning and end of each line
            var lines = content.Split(new[] { Environment.NewLine, "\n", "\r\n" }, StringSplitOptions.RemoveEmptyEntries);
            var cleanedLines = lines.Select(line => line.Trim('"')).ToList();
            var cleanedContent = string.Join(Environment.NewLine, cleanedLines);

            logger.LogInformation("CSV content cleaned. Processing {LineCount} lines", cleanedLines.Count);

            // Configure CsvHelper
            var configuration = new CsvConfiguration(CultureInfo.InvariantCulture)
            {
                HasHeaderRecord = true,
                MissingFieldFound = null, // Ignore missing fields
                HeaderValidated = null, // Don't validate headers
                TrimOptions = CsvHelper.Configuration.TrimOptions.Trim,
                BadDataFound = null // Ignore bad data
            };

            using var reader = new CsvReader(new StringReader(cleanedContent), configuration);
            var records = reader.GetRecords<BorderFlowAnalyticsRecord>().ToList();

            logger.LogInformation("Successfully parsed {RecordCount} records from CSV", records.Count);
            return records;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Error parsing CSV content");
            throw;
        }
    }
}