using DailyLedgerSystem.Models;
using DailyLedgerSystem.ViewModels;

namespace DailyLedgerSystem.Services
{
    public interface IMonthlyBillService
    {
        Task<MonthlyBill> GenerateBillAsync(int customerId, int month, int year);
        Task<MonthlyBillDetailViewModel?> GetBillDetailAsync(int billId);
        Task UpdatePaymentAsync(int monthlyBillId, decimal amount, DateTime paymentDate, string paymentMode, string? notes,string userId);
        Task<List<MonthlyBill>> GetPendingBillsAsync();
    }
}
