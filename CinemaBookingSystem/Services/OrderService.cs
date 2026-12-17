using CinemaBookingSystem.Data;
using CinemaBookingSystem.ViewModels.Checkout;
using Microsoft.EntityFrameworkCore;

namespace CinemaBookingSystem.Services
{
    public class OrderService
    {
        private readonly ApplicationDbContext _context;

        public OrderService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<ConfirmationViewModel?> GetOrderAsync(
            string userId, int orderId)
        {
            // Only the owner can open the order.
            var order = await _context.Orders
                .AsNoTracking()
                .Where(o => o.Id == orderId && o.UserId == userId)
                .Select(o => new
                {
                    o.Id,
                    o.OrderDate,
                    o.Status,
                    o.TotalAmount,
                    TransactionReference = o.Payments
                        .Select(p => p.TransactionReference)
                        .FirstOrDefault(),
                    Items = o.OrderItems.Select(oi => new
                    {
                        oi.ScreeningId,
                        MovieTitle = oi.Screening.Movie.Title,
                        CinemaHallName = oi.Screening.CinemaHall.Name,
                        oi.Screening.StartTime,
                        oi.Screening.EndTime,
                        oi.Seat.RowNumber,
                        oi.Seat.SeatNumber,
                        oi.Seat.SeatType,
                        oi.Price
                    }).ToList()
                })
                .FirstOrDefaultAsync();

            if (order == null)
            {
                return null;
            }

            return new ConfirmationViewModel
            {
                OrderId = order.Id,
                OrderDate = RigaTime.FromUtc(order.OrderDate),
                Status = order.Status,
                TotalAmount = order.TotalAmount,
                TransactionReference = order.TransactionReference,
                Screenings = order.Items
                    .GroupBy(i => i.ScreeningId)
                    .Select(g =>
                    {
                        var first = g.First();

                        return new ConfirmationScreeningViewModel
                        {
                            MovieTitle = first.MovieTitle,
                            CinemaHallName = first.CinemaHallName,
                            StartTime = RigaTime.FromUtc(first.StartTime),
                            EndTime = RigaTime.FromUtc(first.EndTime),
                            Tickets = g
                                .OrderBy(i => i.RowNumber)
                                .ThenBy(i => i.SeatNumber)
                                .Select(i => new ConfirmationTicketViewModel
                                {
                                    SeatLabel = $"{i.RowNumber}{i.SeatNumber}",
                                    SeatType = i.SeatType,
                                    Price = i.Price
                                })
                                .ToList()
                        };
                    })
                    .OrderBy(s => s.StartTime)
                    .ToList()
            };
        }
    }
}