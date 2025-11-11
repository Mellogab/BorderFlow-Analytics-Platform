using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Frontex.Infrastructure.EntityFramework.Entities;

public class EventTypeDimension
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int EventTypeId { get; set; } // Surrogate key - auto-increment

    public int EventTypeKey { get; set; } // Business key from CSV
    public string EventTypeName { get; set; }
}
