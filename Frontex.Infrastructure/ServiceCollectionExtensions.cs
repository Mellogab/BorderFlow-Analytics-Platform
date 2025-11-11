

using Frontex.Infrastructure.EntityFramework;
using Frontex.Infrastructure.Interfaces;
using Frontex.Infrastructure.Jobs;
using Hangfire;
using Hangfire.MemoryStorage;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace Microsoft.Extensions.DependencyInjection;
public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddFrontexInfrastructureServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        // Configure EF Core InMemory Database
        services.AddDbContext<FrontexDbContext>(options =>
        {
            options.UseInMemoryDatabase("BorderControlDatabase");
            // Disable tracking by default for better performance with read-heavy operations
            options.UseQueryTrackingBehavior(QueryTrackingBehavior.NoTracking);
        });

        //Dependency injection section
        services.AddScoped<IExtractTransformAndLoadBorderControlDataRecurringJob, ExtractTransformAndLoadBorderControlDataRecurringJob>();

        // Hangfire
        services.AddHangfire(config => config
            .SetDataCompatibilityLevel(CompatibilityLevel.Version_180)
            .UseSimpleAssemblyNameTypeSerializer()
            .UseRecommendedSerializerSettings()
            .UseMemoryStorage());

        services.AddHangfireServer();

        return services;
    }

    public static void ConfigureHangfireJobs(this IServiceProvider serviceProvider, IConfiguration configuration)
    {
        var extractTransformAndLoadBorderControlDataRecurringJobCron = configuration["BackgroundJobs:ExtractTransformAndLoadBorderControlDataRecurringCron"] ?? "* * * * *"; // 06h Brasília (09h UTC)

        RecurringJob.AddOrUpdate<IExtractTransformAndLoadBorderControlDataRecurringJob>(
            "extract-transform-and-load-border-control-data-recurring-job",
            x => x.HandleAsync(),
            extractTransformAndLoadBorderControlDataRecurringJobCron);
    }
}