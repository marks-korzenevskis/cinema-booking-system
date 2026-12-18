using CinemaBookingSystem.ViewModels.Checkout;
using QRCoder;
using QuestPDF.Fluent;
using QuestPDF.Helpers;

namespace CinemaBookingSystem.Services
{
    public class TicketPdfService
    {
        // Ja onlyTicketCode ir norādīts, PDF satur tikai šo biļeti.
        public byte[] Generate(ConfirmationViewModel order, Guid? onlyTicketCode = null)
        {
            var tickets = order.Screenings
                .SelectMany(s => s.Tickets.Select(t => (Screening: s, Ticket: t)))
                .Where(x => onlyTicketCode == null || x.Ticket.TicketCode == onlyTicketCode)
                .ToList();

            return Document.Create(container =>
            {
                // Viena biļete = viena lapa
                foreach (var (screening, ticket) in tickets)
                {
                    var qr = CreateQr(ticket.TicketCode.ToString());

                    container.Page(page =>
                    {
                        page.Size(PageSizes.A5.Landscape());
                        page.Margin(30);
                        page.DefaultTextStyle(x => x.FontSize(12));

                        page.Header()
                            .Background("#8B5CF6")
                            .Padding(10)
                            .Text("Cinema Booking System · Ticket")
                            .FontColor(Colors.White)
                            .FontSize(14)
                            .Bold();

                        page.Content().PaddingVertical(15).Row(row =>
                        {
                            row.RelativeItem().Column(column =>
                            {
                                column.Spacing(6);

                                column.Item().Text(screening.MovieTitle)
                                    .FontSize(22).Bold();

                                column.Item().Text(
                                    $"{screening.StartTime:dd.MM.yyyy}  " +
                                    $"{screening.StartTime:HH:mm} - {screening.EndTime:HH:mm}");

                                column.Item().Text($"Hall: {screening.CinemaHallName}");

                                column.Item().PaddingTop(10)
                                    .Text($"Seat {ticket.SeatLabel} ({ticket.SeatType})")
                                    .FontSize(18).Bold();

                                column.Item().Text($"{ticket.Price:0.00} €");
                            });

                            row.ConstantItem(150).AlignMiddle().Image(qr);
                        });

                        page.Footer()
                            .Text($"Order #{order.OrderId} · {ticket.TicketCode}")
                            .FontSize(9)
                            .FontColor(Colors.Grey.Darken1);
                    });
                }
            }).GeneratePdf();
        }

        private static byte[] CreateQr(string content)
        {
            using var generator = new QRCodeGenerator();
            using var data = generator.CreateQrCode(content, QRCodeGenerator.ECCLevel.Q);
            return new PngByteQRCode(data).GetGraphic(10);
        }
    }
}