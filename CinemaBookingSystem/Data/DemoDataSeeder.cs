using CinemaBookingSystem.Models.Entities;
using CinemaBookingSystem.Services;
using Microsoft.EntityFrameworkCore;

namespace CinemaBookingSystem.Data
{
    // Creates demo data for local development
    // Runs only in the Development environment and only into an empty database.
    public static class DemoDataSeeder
    {
        public static async Task SeedAsync(ApplicationDbContext context)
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
            await SeedScreeningsAsync(context, halls, movies);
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
    }
}
