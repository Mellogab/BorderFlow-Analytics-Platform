using Frontex.Infrastructure.EntityFramework.Entities;
using Microsoft.EntityFrameworkCore;

namespace Frontex.Infrastructure.EntityFramework
{
    public class FrontexDbContext(DbContextOptions<FrontexDbContext> options) : DbContext(options)
    {
        public DbSet<PassengerDimension> PassengerDimensions { get; set; }
        public DbSet<DateDimension> DateDimensions { get; set; }
        public DbSet<CountryDimension> CountryDimensions { get; set; }
        public DbSet<CheckpointDimension> CheckpointDimensions { get; set; }
        public DbSet<EventTypeDimension> EventTypeDimensions { get; set; }
        public DbSet<FactBorderActivity> FactBorderActivities { get; set; }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<PassengerDimension>()
                .HasKey(p => p.PassengerId);

            modelBuilder.Entity<DateDimension>()
                .HasKey(d => d.DateKey);

            modelBuilder.Entity<CountryDimension>()
                .HasKey(c => c.CountryId);

            modelBuilder.Entity<CheckpointDimension>()
                .HasKey(cp => cp.CheckpointId);

            modelBuilder.Entity<EventTypeDimension>()
                .HasKey(e => e.EventTypeId);

            modelBuilder.Entity<FactBorderActivity>()
                .HasKey(f => f.ActivityId);

            modelBuilder.Entity<PassengerDimension>()
                .HasIndex(p => p.PassportId)
                .IsUnique(false);

            modelBuilder.Entity<CountryDimension>()
                .HasIndex(c => c.CountryKey)
                .IsUnique();

            modelBuilder.Entity<CheckpointDimension>()
                .HasIndex(cp => cp.CheckpointKey)
                .IsUnique();

            modelBuilder.Entity<EventTypeDimension>()
                .HasIndex(e => e.EventTypeKey)
                .IsUnique();

            modelBuilder.Entity<FactBorderActivity>()
                .HasOne(f => f.Passenger)
                .WithMany()
                .HasForeignKey(f => f.PassengerId)
                .OnDelete(DeleteBehavior.Restrict);

            modelBuilder.Entity<FactBorderActivity>()
                .HasOne(f => f.Date)
                .WithMany()
                .HasForeignKey(f => f.DateKey);

            modelBuilder.Entity<FactBorderActivity>()
                .HasOne(f => f.Country)
                .WithMany()
                .HasForeignKey(f => f.CountryId);

            modelBuilder.Entity<FactBorderActivity>()
                .HasOne(f => f.Checkpoint)
                .WithMany()
                .HasForeignKey(f => f.CheckpointId);

            modelBuilder.Entity<FactBorderActivity>()
                .HasOne(f => f.EventType)
                .WithMany()
                .HasForeignKey(f => f.EventTypeId);
        }
    }
}
