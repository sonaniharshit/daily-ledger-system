using DailyLedgerSystem.Data;
using DailyLedgerSystem.Models;
using DailyLedgerSystem.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace DailyLedgerSystem.Services
{
    public class MonthlyBillService : IMonthlyBillService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<MonthlyBillService> _logger;

        public MonthlyBillService(
            ApplicationDbContext context,
            ILogger<MonthlyBillService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<MonthlyBill> GenerateBillAsync(
            int customerId,
            int month,
            int year)
        {
            try
            {
                var entries = await _context.DailyEntries
                    .Where(x =>
                        x.CustomerId == customerId &&
                        x.EntryDate.Month == month &&
                        x.EntryDate.Year == year &&
                        !x.IsDeleted)
                    .ToListAsync();

                if (!entries.Any())
                {
                    throw new Exception("No daily entries found for selected customer, month and year.");
                }

                var totalAmount = entries.Sum(x => x.TotalAmount);

                var bill = await _context.MonthlyBills
                    .IgnoreQueryFilters()
                    .FirstOrDefaultAsync(x =>
                        x.CustomerId == customerId &&
                        x.Month == month &&
                        x.Year == year);

                if (bill == null)
                {
                    bill = new MonthlyBill
                    {
                        CustomerId = customerId,
                        Month = month,
                        Year = year,
                        PaidAmount = 0,
                        GeneratedDate = DateTime.UtcNow,
                        CreatedDate = DateTime.UtcNow,
                        IsDeleted = false
                    };

                    _context.MonthlyBills.Add(bill);

                    await _context.SaveChangesAsync();

                    bill.InvoiceNumber = await GenerateInvoiceNumberAsync(year);
                }

                if (bill.IsDeleted)
                {
                    bill.IsDeleted = false;
                    bill.DeletedBy = null;
                    bill.DeletedDate = null;
                    bill.PaidAmount = 0;
                    bill.PaymentDate = null;
                    bill.PaymentMode = null;
                }

                bill.TotalAmount = totalAmount;
                bill.PendingAmount = totalAmount - bill.PaidAmount;

                if (bill.PendingAmount < 0)
                    bill.PendingAmount = 0;

                bill.Status = bill.PendingAmount <= 0
                    ? BillStatus.Paid
                    : bill.PaidAmount > 0
                        ? BillStatus.PartialPaid
                        : BillStatus.Unpaid;

                bill.UpdatedDate = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                return bill;
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error while generating monthly bill. CustomerId: {CustomerId}, Month: {Month}, Year: {Year}",
                    customerId,
                    month,
                    year);

                throw;
            }
        }

        public async Task<MonthlyBillDetailViewModel?> GetBillDetailAsync(int billId)
        {
            try
            {
                var bill = await _context.MonthlyBills
                    .Where(x => !x.IsDeleted)
                    .Include(x => x.Customer)
                    .FirstOrDefaultAsync(x => x.Id == billId);

                if (bill == null)
                    return null;

                var entries = await _context.DailyEntries
                    .Where(x =>
                        x.CustomerId == bill.CustomerId &&
                        x.EntryDate.Month == bill.Month &&
                        x.EntryDate.Year == bill.Year &&
                        !x.IsDeleted)
                    .Include(x => x.Product)
                    .OrderBy(x => x.EntryDate)
                    .ToListAsync();

                return new MonthlyBillDetailViewModel
                {
                    Bill = bill,
                    Entries = entries
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error while loading monthly bill details. BillId: {BillId}",
                    billId);

                throw;
            }
        }

        public async Task UpdatePaymentAsync(
            int monthlyBillId,
            decimal amount,
            DateTime paymentDate,
            string paymentMode,
            string? notes,
            string userId)
        {
            try
            {
                var bill = await _context.MonthlyBills
                    .FirstOrDefaultAsync(x =>
                        x.Id == monthlyBillId &&
                        !x.IsDeleted);

                if (bill == null)
                    throw new Exception("Bill not found.");

                if (amount <= 0)
                    throw new Exception(
                        "Payment amount must be greater than zero.");

                if (amount > bill.PendingAmount)
                    throw new Exception(
                        "Payment amount cannot be greater than pending amount.");

                var payment = new Payment
                {
                    MonthlyBillId = monthlyBillId,
                    Amount = amount,
                    PaymentDate = paymentDate,
                    PaymentMode = paymentMode,
                    Notes = notes,
                    CreatedBy = userId,
                    CreatedDate = DateTime.UtcNow,
                    IsDeleted = false
                };

                bill.UpdatedBy = userId;
                bill.UpdatedDate = DateTime.UtcNow;

                _context.Payments.Add(payment);

                bill.PaidAmount += amount;
                bill.PendingAmount =
                    bill.TotalAmount - bill.PaidAmount;

                bill.PaymentDate = paymentDate;
                bill.PaymentMode = paymentMode;

                if (bill.PendingAmount <= 0)
                {
                    bill.PendingAmount = 0;
                    bill.Status = BillStatus.Paid;
                }
                else if (bill.PaidAmount > 0)
                {
                    bill.Status = BillStatus.PartialPaid;
                }
                else
                {
                    bill.Status = BillStatus.Unpaid;
                }

                await _context.SaveChangesAsync();
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error while updating payment. BillId: {BillId}, Amount: {Amount}",
                    monthlyBillId,
                    amount);

                throw;
            }
        }

        public async Task<List<MonthlyBill>> GetPendingBillsAsync()
        {
            return await _context.MonthlyBills
                .Where(x => !x.IsDeleted && x.PendingAmount > 0)
                .Include(x => x.Customer)
                .OrderByDescending(x => x.Year)
                .ThenByDescending(x => x.Month)
                .ThenByDescending(x => x.Id)
                .ToListAsync();
        }

        private async Task<string> GenerateInvoiceNumberAsync(int year)
        {
            var lastInvoice = await _context.MonthlyBills
                .Where(x => x.InvoiceNumber.StartsWith($"INV-{year}-"))
                .OrderByDescending(x => x.Id)
                .Select(x => x.InvoiceNumber)
                .FirstOrDefaultAsync();

            int nextNumber = 1;

            if (!string.IsNullOrWhiteSpace(lastInvoice))
            {
                var lastPart = lastInvoice.Split('-').Last();

                if (int.TryParse(lastPart, out int current))
                {
                    nextNumber = current + 1;
                }
            }

            return $"INV-{year}-{nextNumber:D4}";
        }
    }
}