using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Frontex.Infrastructure.EntityFramework.Entities;

public class CountryDimension
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int CountryId { get; set; } 

    public int CountryKey { get; set; }
    public string CountryName { get; set; }
    public string CountryCode { get; set; }
    public bool IsSchengenArea { get; set; }
}
