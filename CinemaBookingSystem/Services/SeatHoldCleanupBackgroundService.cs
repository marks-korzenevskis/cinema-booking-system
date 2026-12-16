using CinemaBookingSystem.Data;
using Microsoft.EntityFrameworkCore;

namespace CinemaBookingSystem.Services
{
    public class SeatHoldCleanupBackgroundService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<SeatHoldCleanupBackgroundService> _logger;

        public SeatHoldCleanupBackgroundService(
            IServiceScopeFactory scopeFactory,
            ILogger<SeatHoldCleanupBackgroundService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(
            CancellationToken stoppingToken)
        {
            _logger.LogInformation(
                "Seat hold cleanup background service started.");

            using var timer = new PeriodicTimer(
                TimeSpan.FromMinutes(1));

            while (await timer.WaitForNextTickAsync(stoppingToken))
            {
                try
                {
                    await DeleteExpiredHoldsAsync(stoppingToken);
                }
                catch (Exception ex)
                {
                    _logger.LogError(
                        ex,
                        "An error occurred while deleting expired seat holds.");
                }
            }
        }

        private async Task DeleteExpiredHoldsAsync(
            CancellationToken cancellationToken)
        {
            using var scope = _scopeFactory.CreateScope();

            var context = scope.ServiceProvider
                .GetRequiredService<ApplicationDbContext>();

            var deletedCount = await context.SeatHolds
                .Where(sh => sh.ExpiresAt <= DateTime.UtcNow)
                .ExecuteDeleteAsync(cancellationToken);

            if (deletedCount > 0)
            {
                _logger.LogInformation(
                    "Deleted {Count} expired seat holds.",
                    deletedCount);
            }
        }
    }
}