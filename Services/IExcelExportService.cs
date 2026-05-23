namespace DailyLedgerSystem.Services
{
    public interface IExcelExportService
    {
        Task<byte[]> ExportMonthlyReportAsync(int month, int year);
    }
}
