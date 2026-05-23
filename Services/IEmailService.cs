namespace DailyLedgerSystem.Services
{
    public interface IEmailService
    {
        Task SendMonthlyBillEmailAsync(int monthlyBillId);
    }
}
