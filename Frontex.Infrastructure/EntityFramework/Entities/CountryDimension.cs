using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Frontex.Infrastructure.EntityFramework.Entities;

public class CountryDimension
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int CountryId { get; set; } // Surrogate key - auto-increment

    public int CountryKey { get; set; } // Business key from CSV
    public string CountryName { get; set; }
    public string CountryCode { get; set; }
}
