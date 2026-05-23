namespace DailyLedgerSystem.Services
{
    public interface IPdfService
    {
        Task<byte[]> GenerateMonthlyBillPdfAsync(int monthlyBillId);
    }
}
