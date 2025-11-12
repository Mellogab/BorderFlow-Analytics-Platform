using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Frontex.Infrastructure.EntityFramework.Entities;

public class EventTypeDimension
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int EventTypeId { get; set; } 

    public int EventTypeKey { get; set; }
    public string EventTypeName { get; set; }
}
