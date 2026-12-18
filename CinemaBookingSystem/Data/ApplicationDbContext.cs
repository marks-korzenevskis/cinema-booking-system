
using CinemaBookingSystem.Models.Entities;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using System.Reflection.Emit;

namespace CinemaBookingSystem.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // Database tables
        public DbSet<Movie> Movies { get; set; }
        public DbSet<Genre> Genres { get; set; }
        public DbSet<CinemaHall> CinemaHalls { get; set; }
        public DbSet<Seat> Seats { get; set; }
        public DbSet<Screening> Screenings { get; set; }
        public DbSet<Order> Orders { get; set; }
        public DbSet<OrderItem> OrderItems { get; set; }
        public DbSet<SeatHold> SeatHolds { get; set; }
        public DbSet<Payment> Payments { get; set; }

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            ConfigureSeat(builder);
            ConfigureScreening(builder);
            ConfigureOrder(builder);
            ConfigureOrderItem(builder);
            ConfigureSeatHold(builder);
            ConfigurePayment(builder);
        }

        // Seat configuration
        private static void ConfigureSeat(ModelBuilder builder)
        {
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
        }

        // Screening configuration
        private static void ConfigureScreening(ModelBuilder builder)
        {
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

        // Order configuration
        private static void ConfigureOrder(ModelBuilder builder)
        {
            builder.Entity<Order>()
                .Property(o => o.TotalAmount)
                .HasPrecision(10, 2);

            builder.Entity<Order>()
                .ToTable(table => table.HasCheckConstraint(
                    "CK_Orders_Status",
                    "\"Status\" IN (0, 1, 2, 3)"
                ));

            builder.Entity<Order>()
                .HasOne(o => o.User)
                .WithMany(u => u.Orders)
                .HasForeignKey(o => o.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        }

        // OrderItem configuration
        private static void ConfigureOrderItem(ModelBuilder builder)
        {
            builder.Entity<OrderItem>()
                .Property(oi => oi.Price)
                .HasPrecision(10, 2);

            builder.Entity<OrderItem>()
                .HasOne(oi => oi.Order)
                .WithMany(o => o.OrderItems)
                .HasForeignKey(oi => oi.OrderId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<OrderItem>()
                .HasOne(oi => oi.Screening)
                .WithMany(s => s.OrderItems)
                .HasForeignKey(oi => oi.ScreeningId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.Entity<OrderItem>()
                .HasOne(oi => oi.Seat)
                .WithMany(s => s.OrderItems)
                .HasForeignKey(oi => oi.SeatId)
                .OnDelete(DeleteBehavior.Restrict);

            // A seat can have only one active order item per screening.
            builder.Entity<OrderItem>()
                .HasIndex(oi => new { oi.ScreeningId, oi.SeatId })
                .IsUnique()
                .HasFilter("\"IsActive\" = true");

            builder.Entity<OrderItem>()
                .Property(oi => oi.TicketCode)
                .HasDefaultValueSql("gen_random_uuid()");

            builder.Entity<OrderItem>()
                .HasIndex(oi => oi.TicketCode)
                .IsUnique();
        }

        // SeatHold configuration
        private static void ConfigureSeatHold(ModelBuilder builder)
        {
            builder.Entity<SeatHold>()
                .HasIndex(sh => new
                {
                    sh.ScreeningId,
                    sh.SeatId
                })
                .IsUnique();

            builder.Entity<SeatHold>()
                .ToTable(table => table.HasCheckConstraint(
                    "CK_SeatHolds_Expiration",
                    "\"ExpiresAt\" > \"CreatedAt\""
                ));

            builder.Entity<SeatHold>()
                .HasOne(sh => sh.User)
                .WithMany(u => u.SeatHolds)
                .HasForeignKey(sh => sh.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<SeatHold>()
                .HasOne(sh => sh.Screening)
                .WithMany(s => s.SeatHolds)
                .HasForeignKey(sh => sh.ScreeningId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.Entity<SeatHold>()
                .HasOne(sh => sh.Seat)
                .WithMany(s => s.SeatHolds)
                .HasForeignKey(sh => sh.SeatId)
                .OnDelete(DeleteBehavior.Cascade);
        }

        // Payment configuration
        private static void ConfigurePayment(ModelBuilder builder)
        {
            builder.Entity<Payment>()
                .Property(p => p.Amount)
                .HasPrecision(10, 2);

            builder.Entity<Payment>()
                .ToTable(table =>
                {
                    table.HasCheckConstraint(
                        "CK_Payments_Status",
                        "\"Status\" IN (0, 1, 2)"
                    );

                    table.HasCheckConstraint(
                        "CK_Payments_PaymentMethod",
                        "\"PaymentMethod\" IN (0, 1)"
                    );
                });

            builder.Entity<Payment>()
                .HasOne(p => p.Order)
                .WithMany(o => o.Payments)
                .HasForeignKey(p => p.OrderId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}
