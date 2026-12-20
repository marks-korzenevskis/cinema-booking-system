using CinemaBookingSystem.Models.Entities;
using CinemaBookingSystem.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace CinemaBookingSystem.Data
{
    // Creates demo data for local development
    // Runs only in the Development environment and only into an empty database.
    public static class DemoDataSeeder
    {
        public static async Task SeedAsync(
            ApplicationDbContext context,
            UserManager<ApplicationUser> userManager)
        {
            // Never touch a database that already has catalog data.
            if (await context.Movies.AnyAsync() ||
                await context.CinemaHalls.AnyAsync() ||
                await context.Genres.AnyAsync())
            {
                return;
            }

            var genres = await SeedGenresAsync(context);
            var halls = await SeedHallsAsync(context);
            var movies = await SeedMoviesAsync(context, genres);
            var screenings = await SeedScreeningsAsync(context, halls, movies);
            var customers = await SeedCustomersAsync(userManager);
            await SeedOrdersAsync(context, customers, screenings);
        }

        // ---------- Genres ----------

        private static async Task<Dictionary<string, Genre>> SeedGenresAsync(
            ApplicationDbContext context)
        {
            var names = new[]
            {
                "Action", "Adventure", "Animation", "Comedy", "Crime", "Drama",
                "Fantasy", "Horror", "Mystery", "Romance", "Sci-Fi", "Thriller"
            };

            var genres = names
                .Select(name => new Genre { Name = name })
                .ToList();

            context.Genres.AddRange(genres);
            await context.SaveChangesAsync();

            return genres.ToDictionary(g => g.Name);
        }

        // ---------- Cinema halls and seats ----------

        private static async Task<List<CinemaHall>> SeedHallsAsync(ApplicationDbContext context)
        {
            var grandHall = CreateHall("Grand Hall", rows: 10, seatsPerRow: 12,
                vipRows: new[] { "I", "J" });

            var studio = CreateHall("Studio", rows: 8, seatsPerRow: 10,
                vipRows: new[] { "H" });

            var lounge = CreateHall("Lounge", rows: 5, seatsPerRow: 8,
                vipRows: new[] { "D", "E" });

            // A few inactive seats, so the admin layout shows them too.
            foreach (var seat in grandHall.Seats.Where(s =>
                s.RowNumber == "A" && s.SeatNumber <= 2))
            {
                seat.IsActive = false;
            }

            context.CinemaHalls.AddRange(grandHall, studio, lounge);
            await context.SaveChangesAsync();

            return new List<CinemaHall> { grandHall, studio, lounge };
        }

        private static CinemaHall CreateHall(
            string name, int rows, int seatsPerRow, string[] vipRows)
        {
            var hall = new CinemaHall { Name = name };

            for (var row = 0; row < rows; row++)
            {
                var rowLabel = ((char)('A' + row)).ToString();

                for (var number = 1; number <= seatsPerRow; number++)
                {
                    hall.Seats.Add(new Seat
                    {
                        RowNumber = rowLabel,
                        SeatNumber = number,
                        SeatType = vipRows.Contains(rowLabel)
                            ? SeatType.VIP
                            : SeatType.Standard
                    });
                }
            }

            return hall;
        }

        // ---------- Movies ----------

        private record DemoMovie(
            string Slug,
            string Title,
            string Description,
            int DurationMinutes,
            DateOnly ReleaseDate,
            string AgeRating,
            string[] Genres,
            bool IsActive = true,
            // false = "coming soon" or finished run, no upcoming screenings
            bool InTheaters = true);

        private static readonly DemoMovie[] DemoMovies =
        {
            new("the-last-lighthouse", "The Last Lighthouse",
                "A keeper of a remote lighthouse discovers that every ship lost in the storm left a message in his logbook.",
                112, new DateOnly(2025, 10, 17), "16+", new[] { "Mystery", "Thriller" }),

            new("orbit-seven", "Orbit Seven",
                "The crew of a small research station must cross a ringed giant to bring back a signal that should not exist.",
                134, new DateOnly(2026, 11, 28), "12+", new[] { "Sci-Fi", "Adventure" }),

            new("paper-moon-cafe", "Paper Moon Cafe",
                "A baker and a night-shift translator keep missing each other in the same small cafe, until one lantern changes everything.",
                98, new DateOnly(2025, 2, 14), "6+", new[] { "Romance", "Comedy" }),

            new("ashes-of-valdria", "Ashes of Valdria",
                "When the last kingdom falls, a wandering warrior must wake the dragon that burned it.",
                148, new DateOnly(2025, 12, 5), "12+", new[] { "Fantasy", "Adventure" }),

            new("midnight-protocol", "Midnight Protocol",
                "A young hacker has one night to stop a hidden program from taking over the city's power grid.",
                121, new DateOnly(2026, 9, 12), "16+", new[] { "Thriller", "Action" }),

            new("the-quiet-orchard", "The Quiet Orchard",
                "Three generations of a family meet one last summer in the orchard that holds all their secrets.",
                105, new DateOnly(2024, 8, 23), "12+", new[] { "Drama" },
                InTheaters: false),

            new("glitch-garden", "Glitch Garden",
                "A clumsy robot gardener tries to save a digital garden from a bug that turns every flower into pixels.",
                92, new DateOnly(2026, 12, 12), "6+", new[] { "Animation", "Comedy" }),

            new("salt-and-thunder", "Salt and Thunder",
                "A stubborn sea captain and her crew race a monster storm to deliver a mysterious cargo.",
                129, new DateOnly(2025, 7, 4), "12+", new[] { "Action", "Adventure" }),

            new("hollow-hill", "Hollow Hill",
                "A family moves into a house on a misty hill and learns why the village never talks about it.",
                101, new DateOnly(2025, 10, 31), "16+", new[] { "Horror" }),

            new("echoes-of-tomorrow", "Echoes of Tomorrow",
                "A scientist meets a copy of herself from the future and has one day to decide whether to listen to her warning.",
                138, new DateOnly(2026, 6, 20), "12+", new[] { "Sci-Fi", "Drama" }),

            new("velvet-ledger", "Velvet Ledger",
                "An elegant accountant uses a secret ledger to plan the perfect heist against the city's richest family.",
                117, new DateOnly(2024, 3, 8), "16+", new[] { "Crime", "Drama" },
                IsActive: false, InTheaters: false),

            new("little-comet", "Little Comet",
                "A tiny comet with a big heart escapes the sky to find the quiet village that makes wishes on it every night.",
                88, new DateOnly(2027, 1, 23), "6+", new[] { "Animation", "Adventure" },
                InTheaters: false),

            new("skyline-run", "Skyline Run",
                "A parkour courier has twenty minutes and one skyline to deliver a package that someone will kill for.",
                109, new DateOnly(2025, 5, 30), "12+", new[] { "Action", "Thriller" }),

            new("the-cartographers-daughter", "The Cartographer's Daughter",
                "Armed with her father's unfinished map, a young woman follows the route to a lost jungle city.",
                126, new DateOnly(2024, 11, 15), "12+", new[] { "Adventure", "Drama" }),

            new("frostbite-station", "Frostbite Station",
                "A winter crew at a polar station hears something knocking from under the ice.",
                107, new DateOnly(2026, 12, 4), "16+", new[] { "Horror", "Sci-Fi" }),

            new("sunday-in-lisbon", "Sunday in Lisbon",
                "Two strangers share one rainy Sunday in the old town and a tram ride that neither will forget.",
                96, new DateOnly(2025, 4, 18), "12+", new[] { "Romance", "Drama" },
                InTheaters: false),

            new("iron-meadow", "Iron Meadow",
                "A retired rider returns to the meadow he once defended, and the old debts return with him.",
                131, new DateOnly(2023, 9, 22), "16+", new[] { "Drama", "Action" },
                IsActive: false, InTheaters: false),

            new("the-clockmakers-secret", "The Clockmaker's Secret",
                "An apprentice finds that the golden pocket watch of her master can turn back exactly one hour.",
                114, new DateOnly(2024, 12, 6), "12+", new[] { "Fantasy", "Mystery" }),

            new("laugh-track", "Laugh Track",
                "A failing stand-up comedian gets one last chance on a live TV show and a very honest audience.",
                94, new DateOnly(2025, 9, 5), "12+", new[] { "Comedy" }),

            new("deep-blue-signal", "Deep Blue Signal",
                "A deep sea submarine follows a repeating signal to a structure on the ocean floor that no map has ever shown.",
                123, new DateOnly(2027, 2, 13), "12+", new[] { "Sci-Fi", "Thriller" },
                InTheaters: false)
        };

        // Returns the created movies by slug (screenings are added in the next step).
        private static async Task<Dictionary<string, Movie>> SeedMoviesAsync(
            ApplicationDbContext context,
            Dictionary<string, Genre> genres)
        {
            var movies = DemoMovies.ToDictionary(
                demo => demo.Slug,
                demo => new Movie
                {
                    Title = demo.Title,
                    Description = demo.Description,
                    DurationMinutes = demo.DurationMinutes,
                    ReleaseDate = demo.ReleaseDate,
                    AgeRating = demo.AgeRating,
                    IsActive = demo.IsActive,
                    PosterUrl = $"/images/posters/{demo.Slug}.webp",
                    Genres = demo.Genres.Select(name => genres[name]).ToList()
                });

            context.Movies.AddRange(movies.Values);
            await context.SaveChangesAsync();

            return movies;
        }

        // ---------- Screenings ----------

        // Start times in Riga time, and the Standard price for each slot.
        private static readonly TimeSpan[] SlotTimes =
        {
            new(12, 0, 0), new(15, 0, 0), new(18, 30, 0), new(21, 30, 0)
        };

        private static readonly decimal[] SlotPrices = { 6.50m, 7.50m, 9.00m, 9.00m };

        private const decimal VipSurcharge = 3.00m;

        private static async Task<List<Screening>> SeedScreeningsAsync(
            ApplicationDbContext context,
            List<CinemaHall> halls,
            Dictionary<string, Movie> movies)
        {
            // Movies that are showing now.
            var showingNow = DemoMovies
                .Where(m => m.IsActive && m.InTheaters)
                .Select(m => movies[m.Slug])
                .ToList();

            // The history also contains two movies that already finished their run.
            var pastPool = showingNow
                .Concat(new[] { movies["the-quiet-orchard"], movies["sunday-in-lisbon"] })
                .ToList();

            var today = RigaTime.FromUtc(DateTime.UtcNow).Date;
            var screenings = new List<Screening>();
            var counter = 0;

            for (var dayOffset = -7; dayOffset <= 10; dayOffset++)
            {
                // Today is skipped: screenings that already started are deactivated
                // by the background service.
                if (dayOffset == 0)
                {
                    continue;
                }

                var isPast = dayOffset < 0;
                var pool = isPast ? pastPool : showingNow;

                for (var hallIndex = 0; hallIndex < halls.Count; hallIndex++)
                {
                    for (var slot = 0; slot < SlotTimes.Length; slot++)
                    {
                        // Two screenings per hall per day; the pattern changes every day.
                        if ((dayOffset + hallIndex + slot) % 2 != 0)
                        {
                            continue;
                        }

                        var movie = pool[counter++ % pool.Count];
                        var start = RigaTime.ToUtc(today.AddDays(dayOffset) + SlotTimes[slot]);

                        screenings.Add(new Screening
                        {
                            Movie = movie,
                            CinemaHall = halls[hallIndex],
                            StartTime = start,
                            EndTime = start.AddMinutes(movie.DurationMinutes),
                            StandardPrice = SlotPrices[slot],
                            VipPrice = SlotPrices[slot] + VipSurcharge,
                            IsActive = !isPast
                        });
                    }
                }
            }

            context.Screenings.AddRange(screenings);
            await context.SaveChangesAsync();

            return screenings;
        }
        // ---------- Customers ----------

        // Demo accounts only exist in the Development database.
        private const string DemoPassword = "Customer123!";

        private static async Task<List<ApplicationUser>> SeedCustomersAsync(
            UserManager<ApplicationUser> userManager)
        {
            var people = new[]
            {
                ("Anna", "Berzina"),
                ("Janis", "Ozols"),
                ("Marta", "Kalnina"),
                ("Peter", "Smith"),
                ("Laura", "Jansone")
            };

            var customers = new List<ApplicationUser>();

            foreach (var (firstName, lastName) in people)
            {
                var email = $"{firstName}.{lastName}@example.com".ToLowerInvariant();

                var user = await userManager.FindByEmailAsync(email);

                if (user == null)
                {
                    user = new ApplicationUser
                    {
                        UserName = email,
                        Email = email,
                        FirstName = firstName,
                        LastName = lastName,
                        EmailConfirmed = true
                    };

                    var result = await userManager.CreateAsync(user, DemoPassword);

                    if (!result.Succeeded)
                    {
                        var errors = string.Join(", ", result.Errors.Select(e => e.Description));
                        throw new InvalidOperationException(
                            $"Failed to create demo customer {email}: {errors}");
                    }

                    await userManager.AddToRoleAsync(user, "Customer");
                }

                customers.Add(user);
            }

            return customers;
        }

        // ---------- Orders ----------

        private static async Task SeedOrdersAsync(
            ApplicationDbContext context,
            List<ApplicationUser> customers,
            List<Screening> screenings)
        {
            var rng = new Random(2026);
            var now = DateTime.UtcNow;

            // Seats that are sold (paid) for each screening.
            var taken = new Dictionary<int, HashSet<int>>();
            var orders = new List<Order>();

            var upcoming = screenings.Where(s => s.IsActive).OrderBy(s => s.StartTime).ToList();
            var past = screenings.Where(s => !s.IsActive).OrderBy(s => s.StartTime).ToList();

            Order NewOrder(Screening screening, int seatCount, DateTime orderDate, OrderStatus status)
            {
                var customer = customers[rng.Next(customers.Count)];
                return CreateOrder(customer, screening, seatCount, orderDate, status, taken, rng);
            }

            // 1. The 12 screenings that start first are busy: many paid orders.
            foreach (var screening in upcoming.Take(12))
            {
                var hallSeats = screening.CinemaHall.Seats.Count(s => s.IsActive);
                var target = Math.Min(rng.Next(6, 25), hallSeats / 2);
                var sold = 0;

                while (sold < target)
                {
                    var seatCount = Math.Min(rng.Next(1, 6), target - sold);
                    var orderDate = now.AddDays(-rng.Next(0, 12)).AddMinutes(-rng.Next(5, 1440));

                    orders.Add(NewOrder(screening, seatCount, orderDate, OrderStatus.Paid));
                    sold += seatCount;
                }
            }

            // 2. History: paid orders for every second past screening,
            //    bought 1-14 days before the screening.
            foreach (var screening in past.Where((_, index) => index % 2 == 0))
            {
                for (var i = rng.Next(1, 3); i > 0; i--)
                {
                    var orderDate = screening.StartTime
                        .AddDays(-rng.Next(1, 14))
                        .AddMinutes(-rng.Next(60, 600));

                    orders.Add(NewOrder(screening, rng.Next(1, 5), orderDate, OrderStatus.Paid));
                }
            }

            // 3. Cancelled and failed orders for some later screenings.
            var statusIndex = 0;

            foreach (var screening in upcoming.Where((_, index) => index % 5 == 2))
            {
                var status = statusIndex++ % 2 == 0
                    ? OrderStatus.Cancelled
                    : OrderStatus.Failed;

                var orderDate = now.AddDays(-rng.Next(1, 7)).AddMinutes(-rng.Next(5, 1440));

                orders.Add(NewOrder(screening, rng.Next(1, 5), orderDate, status));
            }

            // Oldest first, so the order numbers follow the order dates.
            context.Orders.AddRange(orders.OrderBy(o => o.OrderDate));
            await context.SaveChangesAsync();
        }

        private static Order CreateOrder(
            ApplicationUser customer,
            Screening screening,
            int seatCount,
            DateTime orderDate,
            OrderStatus status,
            Dictionary<int, HashSet<int>> taken,
            Random rng)
        {
            if (!taken.TryGetValue(screening.Id, out var takenSeats))
            {
                takenSeats = new HashSet<int>();
                taken[screening.Id] = takenSeats;
            }

            var hallSeats = screening.CinemaHall.Seats.Where(s => s.IsActive).ToList();
            var seats = PickSeats(hallSeats, takenSeats, seatCount, rng);

            // Only a paid order keeps its seats sold.
            var keepsSeats = status == OrderStatus.Paid;

            var order = new Order
            {
                UserId = customer.Id,
                OrderDate = orderDate,
                Status = status
            };

            foreach (var seat in seats)
            {
                order.OrderItems.Add(new OrderItem
                {
                    Screening = screening,
                    Seat = seat,
                    Price = seat.SeatType == SeatType.VIP
                        ? screening.VipPrice
                        : screening.StandardPrice,
                    IsActive = keepsSeats
                });

                if (keepsSeats)
                {
                    takenSeats.Add(seat.Id);
                }
            }

            order.TotalAmount = order.OrderItems.Sum(i => i.Price);

            // A cancelled order was paid before it was cancelled.
            var paymentSucceeded = status != OrderStatus.Failed;

            order.Payments.Add(new Payment
            {
                Amount = order.TotalAmount,
                CreatedAt = orderDate,
                ProcessedAt = orderDate.AddSeconds(2),
                Status = paymentSucceeded ? PaymentStatus.Succeeded : PaymentStatus.Failed,
                PaymentMethod = PaymentMethod.Card,
                TransactionReference = paymentSucceeded ? $"TEST-{Guid.NewGuid():N}" : null
            });

            return order;
        }

        // Prefers seats next to each other in one row; falls back to any free seats.
        private static List<Seat> PickSeats(
            List<Seat> hallSeats,
            HashSet<int> takenSeats,
            int count,
            Random rng)
        {
            var free = hallSeats.Where(s => !takenSeats.Contains(s.Id)).ToList();

            foreach (var row in free.GroupBy(s => s.RowNumber).OrderBy(_ => rng.Next()))
            {
                var ordered = row.OrderBy(s => s.SeatNumber).ToList();
                var blocks = new List<List<Seat>>();

                for (var i = 0; i + count <= ordered.Count; i++)
                {
                    var block = ordered.Skip(i).Take(count).ToList();

                    // The seat numbers must follow each other without a gap.
                    if (block[^1].SeatNumber - block[0].SeatNumber == count - 1)
                    {
                        blocks.Add(block);
                    }
                }

                if (blocks.Count > 0)
                {
                    return blocks[rng.Next(blocks.Count)];
                }
            }

            return free.OrderBy(_ => rng.Next()).Take(count).ToList();
        }
    }
}
