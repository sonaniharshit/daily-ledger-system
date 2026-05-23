using DailyLedgerSystem.Data;
using DailyLedgerSystem.Models;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace DailyLedgerSystem.Services
{
    public class EmailService : IEmailService
    {
        private readonly ApplicationDbContext _context;
        private readonly IConfiguration _configuration;
        private readonly IMonthlyBillService _billService;
        private readonly IPdfService _pdfService;

        public EmailService(ApplicationDbContext context, IConfiguration configuration, IMonthlyBillService billService, IPdfService pdfService)
        {
            _context = context;
            _configuration = configuration;
            _billService = billService;
            _pdfService = pdfService;
        }

        public async Task SendMonthlyBillEmailAsync(int monthlyBillId)
        {
            var detail = await _billService.GetBillDetailAsync(monthlyBillId);

            if (detail == null)
                throw new Exception("Bill not found.");

            var bill = detail.Bill;
            var customer = bill.Customer;

            if (customer == null || string.IsNullOrWhiteSpace(customer.Email))
                throw new Exception("Customer email not found.");

            var businessName =
                _configuration["BusinessSettings:BusinessName"] ?? "My Business";

            var monthName =
                new DateTime(bill.Year, bill.Month, 1).ToString("MMMM yyyy");

            var itemRows = string.Join("",
                detail.Entries.Select(x =>
                    $"<tr>" +
                    $"<td>{x.EntryDate:dd-MM-yyyy}</td>" +
                    $"<td>{x.Product?.ProductName}</td>" +
                    $"<td>{x.Quantity}</td>" +
                    $"<td>{x.Price:C}</td>" +
                    $"<td>{x.TotalAmount:C}</td>" +
                    $"</tr>"));

            var body = $@"
            <h2>{businessName}</h2>

            <p>Hello {customer.Name},</p>

            <p>Your bill for <b>{monthName}</b> has been generated.</p>

            <p>
                Please find the attached PDF invoice.
            </p>

            <p>
                Thank you for your business.
            </p>";

            var pdfBytes =
                await _pdfService.GenerateMonthlyBillPdfAsync(monthlyBillId);

            var invoiceNo = string.IsNullOrWhiteSpace(bill.InvoiceNumber)
                ? $"INV-{bill.Id:D4}"
                : bill.InvoiceNumber;

            var message = new MimeMessage();

            message.From.Add(
                new MailboxAddress(
                    _configuration["SmtpSettings:FromName"],
                    _configuration["SmtpSettings:FromEmail"]));

            message.To.Add(
                MailboxAddress.Parse(customer.Email));

            message.Subject = $"Monthly Bill - {monthName}";

            var builder = new BodyBuilder
            {
                HtmlBody = body
            };

            builder.Attachments.Add(
                $"{invoiceNo}.pdf",
                pdfBytes,
                new ContentType("application", "pdf"));

            message.Body = builder.ToMessageBody();

            var log = new EmailLog
            {
                CustomerId = customer.Id,
                MonthlyBillId = bill.Id,
                ToEmail = customer.Email,
                Subject = message.Subject,
                Body = body
            };

            try
            {
                using var smtp = new SmtpClient();

                await smtp.ConnectAsync(
                    _configuration["SmtpSettings:Host"],
                    int.Parse(_configuration["SmtpSettings:Port"] ?? "587"),
                    SecureSocketOptions.StartTls);

                await smtp.AuthenticateAsync(
                    _configuration["SmtpSettings:Username"],
                    _configuration["SmtpSettings:Password"]);

                await smtp.SendAsync(message);

                await smtp.DisconnectAsync(true);

                log.IsSent = true;
            }
            catch (Exception ex)
            {
                log.IsSent = false;
                log.ErrorMessage = ex.Message;
                throw;
            }
            finally
            {
                _context.EmailLogs.Add(log);
                await _context.SaveChangesAsync();
            }
        }
    }
}
