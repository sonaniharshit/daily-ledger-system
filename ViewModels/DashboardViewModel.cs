using DailyLedgerSystem.Models;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DailyLedgerSystem.ViewModels
{
    public class DashboardViewModel
    {
        public int SelectedMonth { get; set; }
        public int TodayEntries { get; set; }

        public decimal CurrentMonthTotalAmount { get; set; }
        public int SelectedYear { get; set; }

        public List<SelectListItem> Months { get; set; } = new();

        public int TotalCustomers { get; set; }
        public decimal PendingPayments { get; set; }
        public decimal PaidPayments { get; set; }

        public int TotalBills { get; set; }
        public int PaidBills { get; set; }
        public int PartialPaidBills { get; set; }
        public int UnpaidBills { get; set; }

        public List<DailyEntry> RecentEntries { get; set; } = new();
    }
}
