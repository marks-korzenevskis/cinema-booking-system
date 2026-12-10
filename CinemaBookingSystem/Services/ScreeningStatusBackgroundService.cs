
using CinemaBookingSystem.Data;
using Microsoft.EntityFrameworkCore;

namespace CinemaBookingSystem.Services
{
    public class ScreeningStatusBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<ScreeningStatusBackgroundService> _logger;

        public ScreeningStatusBackgroundService(
            IServiceScopeFactory scopeFactory,
            ILogger<ScreeningStatusBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            _logger.LogInformation(
                "Screening status background service started.");

            using var timer = new PeriodicTimer(
                TimeSpan.FromMinutes(1));

            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    await DeactivateStartedScreeningsAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "An error occurred while updating screening statuses.");
                }
            }
        }

        private async Task DeactivateStartedScreeningsAsync(
            CancellationToken cancellationToken)
        {
            using var scope = _scopeFactory.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var currentTime = DateTime.UtcNow;

            var startedScreenings = await context.Screenings
                .Where(s =>
                    s.IsActive &&
                    s.StartTime <= currentTime)
                .ToListAsync(cancellationToken);

            if (!startedScreenings.Any())
            {
                return;
            }

            foreach (var screening in startedScreenings)
            {
                screening.IsActive = false;
            }

            await context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Deactivated {Count} screenings.",
                startedScreenings.Count);
        }
    }
}
