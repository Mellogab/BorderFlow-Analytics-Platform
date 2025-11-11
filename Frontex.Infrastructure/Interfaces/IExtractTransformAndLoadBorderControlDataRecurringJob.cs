namespace Frontex.Infrastructure.Interfaces;

/// <summary>
/// Background job interface for persist border control dara into database 
/// </summary>
public interface IExtractTransformAndLoadBorderControlDataRecurringJob
{
    /// <summary>
    /// Executes the job to to retrived data from external souce (such ah csv), transform it and load into database
    /// </summary>
    /// <returns>A task representing the asynchronous operation</returns>
    Task HandleAsync();
}
