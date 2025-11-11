using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace Frontex.Infrastructure.EntityFramework.Entities;

public class PassengerDimension
{
    [Key]
    [DatabaseGenerated(DatabaseGeneratedOption.Identity)]
    public int PassengerId { get; set; } // Surrogate key - auto-increment

    public string PassportId { get; set; } // Business key from CSV

    public string FullName { get; set; }
    public DateTime DateOfBirth { get; set; }
    public string Nationality { get; set; }

    // Navigation property removed to avoid circular references in serialization
    // FactBorderActivity already has the reference to Passenger
}
