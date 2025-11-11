using System.ComponentModel.DataAnnotations;

namespace Frontex.Infrastructure.EntityFramework.Entities;

public class DateDimension
{
    [Key]
    public int DateKey { get; set; } // YYYYMMDD formato inteiro

    public DateTime Date { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
    public int Day { get; set; }
    public string DayOfWeek { get; set; }
}
