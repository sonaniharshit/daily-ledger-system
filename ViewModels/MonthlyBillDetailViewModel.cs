using DailyLedgerSystem.Models;

namespace DailyLedgerSystem.ViewModels
{
    public class MonthlyBillDetailViewModel
    {
        public MonthlyBill Bill { get; set; } = new();
        public List<DailyEntry> Entries { get; set; } = new();
    }

    public class AutoBillingResult
    {
        public int Month { get; set; }
        public int Year { get; set; }

        public int TotalCustomers { get; set; }

        public int GeneratedBills { get; set; }
        public int FailedBills { get; set; }

        public int SentEmails { get; set; }
        public int FailedEmails { get; set; }
    }
}
