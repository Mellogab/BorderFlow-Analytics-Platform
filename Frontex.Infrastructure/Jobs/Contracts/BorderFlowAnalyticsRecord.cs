namespace Frontex.Infrastructure.Jobs.Contracts
{
    /// <summary>
    /// Record representing a row from the BorderControl CSV file
    /// Maps to the CSV columns for ETL processing
    /// </summary>
    public class BorderFlowAnalyticsRecord
    {
        public int ActivityId { get; set; }
        public string PassportId { get; set; }
        public string FullName { get; set; }
        public int DateKey { get; set; }
        public DateTime Date { get; set; }

        // Additional date fields from CSV (not used in dimensional model but present in CSV)
        public int Year { get; set; }
        public int Month { get; set; }
        public int Day { get; set; }
        public string DayOfWeek { get; set; }

        public string Nationality { get; set; }
        public int CountryKey { get; set; }
        public string CountryName { get; set; }
        public string CountryCode { get; set; }
        public int CheckpointKey { get; set; }
        public string CheckpointName { get; set; }
        public string Location { get; set; }
        public int EventTypeKey { get; set; }
        public string EventTypeName { get; set; }
        public int Quantity { get; set; }
    }
}
