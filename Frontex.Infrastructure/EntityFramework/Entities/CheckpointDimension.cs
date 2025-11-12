using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Frontex.Infrastructure.EntityFramework.Entities;

public class CheckpointDimension
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int CheckpointId { get; set; }

    public int CheckpointKey { get; set; }
    public string CheckpointName { get; set; }
    public double Latitude { get; set; }
    public double Longitude { get; set; }
}
