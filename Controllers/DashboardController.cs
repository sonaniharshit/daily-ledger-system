using DailyLedgerSystem.Data;
using DailyLedgerSystem.Models;
using DailyLedgerSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DailyLedgerSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class DashboardController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<DashboardController> _logger;

        public DashboardController(
            ApplicationDbContext context,
            ILogger<DashboardController> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<IActionResult> Index(int? month, int? year)
        {
            try
            {
                var today = DateTime.Today;

                var selectedMonth = month ?? today.Month;
                var selectedYear = year ?? today.Year;

                var monthlyBills = _context.MonthlyBills
                    .Where(x =>
                        !x.IsDeleted &&
                        x.Month == selectedMonth &&
                        x.Year == selectedYear);

                var model = new DashboardViewModel
                {
                    SelectedMonth = selectedMonth,
                    SelectedYear = selectedYear,

                    Months = Enumerable.Range(1, 12)
                        .Select(i => new SelectListItem
                        {
                            Value = i.ToString(),
                            Text = System.Globalization.CultureInfo.CurrentCulture
                                .DateTimeFormat
                                .GetMonthName(i),
                            Selected = i == selectedMonth
                        })
                        .ToList(),

                    TotalCustomers = await _context.Customers
                        .CountAsync(x => !x.IsDeleted),

                    TodayEntries = await _context.DailyEntries
                        .CountAsync(x =>
                            !x.IsDeleted &&
                            x.EntryDate.Date == today),

                    CurrentMonthTotalAmount = await _context.DailyEntries
                        .Where(x =>
                            !x.IsDeleted &&
                            x.EntryDate.Month == selectedMonth &&
                            x.EntryDate.Year == selectedYear)
                        .SumAsync(x => (decimal?)x.TotalAmount) ?? 0,

                    PendingPayments = await monthlyBills
                        .SumAsync(x => (decimal?)x.PendingAmount) ?? 0,

                    PaidPayments = await monthlyBills
                        .SumAsync(x => (decimal?)x.PaidAmount) ?? 0,

                    TotalBills = await monthlyBills.CountAsync(),

                    PaidBills = await monthlyBills
                        .CountAsync(x => x.Status == BillStatus.Paid),

                    PartialPaidBills = await monthlyBills
                        .CountAsync(x => x.Status == BillStatus.PartialPaid),

                    UnpaidBills = await monthlyBills
                        .CountAsync(x => x.Status == BillStatus.Unpaid),

                    RecentEntries = await _context.DailyEntries
                        .Where(x =>
                            !x.IsDeleted &&
                            x.EntryDate.Month == selectedMonth &&
                            x.EntryDate.Year == selectedYear)
                        .Include(x => x.Customer)
                        .Include(x => x.Product)
                        .OrderByDescending(x => x.EntryDate)
                        .ThenByDescending(x => x.Id)
                        .Take(10)
                        .ToListAsync()
                };

                return View(model);
            }
            catch
            {
                TempData["Error"] = "Something went wrong while loading dashboard.";

                return View(new DashboardViewModel
                {
                    SelectedMonth = DateTime.Today.Month,
                    SelectedYear = DateTime.Today.Year,
                    Months = Enumerable.Range(1, 12)
                        .Select(i => new SelectListItem
                        {
                            Value = i.ToString(),
                            Text = System.Globalization.CultureInfo.CurrentCulture
                                .DateTimeFormat
                                .GetMonthName(i),
                            Selected = i == DateTime.Today.Month
                        })
                        .ToList()
                });
            }
        }
    }
}