using CinemaBookingSystem.Data;
using CinemaBookingSystem.Models.Entities;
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
        public Task<ConfirmationViewModel?> GetOrderAsync(
            string userId, int orderId)
        {
            // Only the owner can open the order.
            return BuildOrderViewModelAsync(
                _context.Orders.Where(o => o.Id == orderId && o.UserId == userId));
        }
        public Task<ConfirmationViewModel?> GetOrderForAdminAsync(int orderId)
        {
            return BuildOrderViewModelAsync(
                _context.Orders.Where(o => o.Id == orderId));
        }
        public async Task<ConfirmationViewModel?> BuildOrderViewModelAsync(
            IQueryable<Order> orders)
        {
            var order = await orders
                .AsNoTracking()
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
                        oi.TicketCode,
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
                CanCancel = order.Items.Any() &&
                IsCancellable(
                    order.Status,
                    order.Items.Min(i => i.StartTime)),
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
                                    TicketCode = i.TicketCode,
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
        public const int CancellationCutoffHours = 2;

        // The single place where the cancellation rule is defined.
        public static bool IsCancellable(
            OrderStatus status, DateTime earliestStartUtc)
        {
            return status == OrderStatus.Paid &&
                   earliestStartUtc > DateTime.UtcNow.AddHours(CancellationCutoffHours);
        }

        public async Task<OrderResult> CancelOrderAsync(
            string userId, int orderId)
        {
            // Only the owner can cancel the order.
            var order = await _context.Orders
                .AsNoTracking()
                .Where(o => o.Id == orderId && o.UserId == userId)
                .Select(o => new
                {
                    o.Status,
                    EarliestStart = o.OrderItems
                        .Min(oi => (DateTime?)oi.Screening.StartTime)
                })
                .FirstOrDefaultAsync();

            if (order == null)
            {
                return OrderResult.Missing();
            }

            if (order.Status != OrderStatus.Paid)
            {
                return OrderResult.Fail("Only paid orders can be cancelled.");
            }

            // Every screening in the order must start later than the cutoff.
            if (order.EarliestStart == null ||
                !IsCancellable(order.Status, order.EarliestStart.Value))
            {
                return OrderResult.Fail(
                    $"Orders can be cancelled up to {CancellationCutoffHours} " +
                    "hours before the screening.");
            }

            return await CancelPaidOrderAsync(orderId);
        }
        public async Task<OrderResult> CancelOrderAsAdminAsync(int orderId)
        {
            var status = await _context.Orders
                .AsNoTracking()
                .Where(o => o.Id == orderId)
                .Select(o => (OrderStatus?)o.Status)
                .FirstOrDefaultAsync();

            if (status == null)
            {
                return OrderResult.Missing();
            }

            // The administrator is not bound by the cancellation cutoff,
            // but only a paid order can be cancelled.
            if (status != OrderStatus.Paid)
            {
                return OrderResult.Fail("Only paid orders can be cancelled.");
            }

            return await CancelPaidOrderAsync(orderId);
        }

        // Shared by the customer and the administrator. The caller has already
        // checked who may cancel the order and whether the rules allow it.
        private async Task<OrderResult> CancelPaidOrderAsync(int orderId)
        {
            await using var transaction =
                await _context.Database.BeginTransactionAsync();

            // The status is part of the condition, so a second request
            // (another tab, double click) finds nothing to cancel.
            var updatedOrders = await _context.Orders
                .Where(o =>
                    o.Id == orderId &&
                    o.Status == OrderStatus.Paid)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(o => o.Status, OrderStatus.Cancelled));

            if (updatedOrders == 0)
            {
                return OrderResult.Fail("This order has already been changed.");
            }

            // The seats become available again, the rows stay as history.
            await _context.OrderItems
                .Where(oi => oi.OrderId == orderId)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(oi => oi.IsActive, false));

            await transaction.CommitAsync();

            return OrderResult.Ok();
        }
    }
}