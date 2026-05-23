using DailyLedgerSystem.Data;
using DailyLedgerSystem.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace DailyLedgerSystem.Services
{
    public class AutoBillSchedulerService : IAutoBillSchedulerService
    {
        private readonly ApplicationDbContext _context;
        private readonly IMonthlyBillService _monthlyBillService;
        private readonly IEmailService _emailService;
        private readonly ILogger<AutoBillSchedulerService> _logger;

        public AutoBillSchedulerService(
            ApplicationDbContext context,
            IMonthlyBillService monthlyBillService,
            IEmailService emailService,
            ILogger<AutoBillSchedulerService> logger)
        {
            _context = context;
            _monthlyBillService = monthlyBillService;
            _emailService = emailService;
            _logger = logger;
        }

        public async Task<AutoBillingResult> GenerateMonthlyBillsAsync()
        {
            var today = DateTime.Today;
            var targetDate = today.AddMonths(-1);
            var month = targetDate.Month;
            var year = targetDate.Year;

            var result = new AutoBillingResult
            {
                Month = month,
                Year = year
            };

            var customerIds = await _context.DailyEntries
                .Where(x =>
                    !x.IsDeleted &&
                    x.EntryDate.Month == month &&
                    x.EntryDate.Year == year &&
                    x.Customer != null &&
                    !x.Customer.IsDeleted &&
                    x.Customer.Status)
                .Select(x => x.CustomerId)
                .Distinct()
                .ToListAsync();

            result.TotalCustomers = customerIds.Count;

            foreach (var customerId in customerIds)
            {
                try
                {
                    var bill = await _monthlyBillService.GenerateBillAsync(
                        customerId,
                        month,
                        year);

                    result.GeneratedBills++;

                    try
                    {
                        await _emailService.SendMonthlyBillEmailAsync(bill.Id);
                        result.SentEmails++;
                    }
                    catch (Exception emailEx)
                    {
                        result.FailedEmails++;

                        _logger.LogError(
                            emailEx,
                            "Auto billing email failed. CustomerId: {CustomerId}, BillId: {BillId}",
                            customerId,
                            bill.Id);
                    }
                }
                catch (Exception ex)
                {
                    result.FailedBills++;

                    _logger.LogError(
                        ex,
                        "Auto bill generation failed. CustomerId: {CustomerId}, Month: {Month}, Year: {Year}",
                        customerId,
                        month,
                        year);
                }
            }

            return result;
        }

        //private string GenerateWhatsAppBillUrl(
        //    string mobile,
        //    string customerName,
        //    int month,
        //    int year,
        //    decimal totalAmount,
        //    decimal paidAmount,
        //    decimal pendingAmount)
        //{
        //    mobile = mobile.Replace("+", "")
        //                   .Replace(" ", "")
        //                   .Replace("-", "")
        //                   .Replace("(", "")
        //                   .Replace(")", "");

        //    if (mobile.Length == 10)
        //        mobile = "91" + mobile;

        //    var monthName = new DateTime(year, month, 1).ToString("MMMM yyyy");

        //    var message =
        //        $"Hello {customerName}, your monthly bill for {monthName} is ready.%0A%0A" +
        //        $"Total Amount: ₹{totalAmount:0.00}%0A" +
        //        $"Paid Amount: ₹{paidAmount:0.00}%0A" +
        //        $"Pending Amount: ₹{pendingAmount:0.00}%0A%0A" +
        //        $"Please make payment. Thank you.";

        //    return $"https://wa.me/{mobile}?text={message}";
        //}
    }
}