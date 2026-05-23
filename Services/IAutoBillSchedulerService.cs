using DailyLedgerSystem.ViewModels;

namespace DailyLedgerSystem.Services
{
    public interface IAutoBillSchedulerService
    {
        Task<AutoBillingResult> GenerateMonthlyBillsAsync();
    }
}
