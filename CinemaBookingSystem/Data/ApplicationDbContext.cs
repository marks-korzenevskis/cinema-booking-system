using CinemaBookingSystem.Models.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace CinemaBookingSystem.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }
        public DbSet<Movie> Movies { get; set; }
        public DbSet<Genre> Genres { get; set; }
        public DbSet<CinemaHall> CinemaHalls { get; set; }
        public DbSet<Seat> Seats { get; set; }
        public DbSet<Screening> Screenings { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Seat>()
                .HasIndex(s => new
                {
                    s.CinemaHallId,
                    s.RowNumber,
                    s.SeatNumber
                })
                .IsUnique();
            builder.Entity<Seat>()
                .ToTable(table => table.HasCheckConstraint(
                    "CK_Seats_SeatType",
                    "\"SeatType\" IN (0, 1)"
            ));
            builder.Entity<Screening>()
                .Property(s => s.StandardPrice)
                .HasPrecision(10, 2);

            builder.Entity<Screening>()
                .Property(s => s.VipPrice)
                .HasPrecision(10, 2);

            builder.Entity<Screening>()
                .HasOne(s => s.Movie)
                .WithMany(m => m.Screenings)
                .HasForeignKey(s => s.MovieId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<Screening>()
                .HasOne(s => s.CinemaHall)
                .WithMany(h => h.Screenings)
                .HasForeignKey(s => s.CinemaHallId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}