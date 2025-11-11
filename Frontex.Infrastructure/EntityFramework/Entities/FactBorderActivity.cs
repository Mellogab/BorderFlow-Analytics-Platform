using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Frontex.Infrastructure.EntityFramework.Entities;

public class FactBorderActivity
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int ActivityId { get; set; } // Auto-increment surrogate key

    public int SourceActivityId { get; set; } // Original ActivityId from CSV (for reference)

    // Foreign Keys using surrogate keys
    public int PassengerId { get; set; }
    [ForeignKey(nameof(PassengerId))]
    public PassengerDimension Passenger { get; set; }

    public int DateKey { get; set; } // DateKey remains as natural key
    [ForeignKey(nameof(DateKey))]
    public DateDimension Date { get; set; }

    public int CountryId { get; set; }
    [ForeignKey(nameof(CountryId))]
    public CountryDimension Country { get; set; }

    public int CheckpointId { get; set; }
    [ForeignKey(nameof(CheckpointId))]
    public CheckpointDimension Checkpoint { get; set; }

    public int EventTypeId { get; set; }
    [ForeignKey(nameof(EventTypeId))]
    public EventTypeDimension EventType { get; set; }

    public int Quantity { get; set; }
}
