using DailyLedgerSystem.Data;
using DailyLedgerSystem.Models;
using DailyLedgerSystem.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DailyLedgerSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ReportsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IExcelExportService _excelExportService;
        private readonly ILogger<ReportsController> _logger;

        public ReportsController(
            ApplicationDbContext context,
            IExcelExportService excelExportService,
            ILogger<ReportsController> logger)
        {
            _context = context;
            _excelExportService = excelExportService;
            _logger = logger;
        }

        public async Task<IActionResult> Index(
             DateTime? startDate,
             DateTime? endDate,
             int? customerId,
             BillStatus? status)
        {
            try
            {
                var query = _context.MonthlyBills
                    .Where(x => !x.IsDeleted)
                    .Include(x => x.Customer)
                    .AsQueryable();

                if (startDate.HasValue)
                {
                    query = query.Where(x => x.GeneratedDate.Date >= startDate.Value.Date);
                }

                if (endDate.HasValue)
                {
                    query = query.Where(x => x.GeneratedDate.Date <= endDate.Value.Date);
                }

                if (customerId.HasValue && customerId.Value > 0)
                {
                    query = query.Where(x => x.CustomerId == customerId.Value);
                }

                if (status.HasValue)
                {
                    query = query.Where(x => x.Status == status.Value);
                }

                ViewBag.Customers = await _context.Customers
                    .Where(x => !x.IsDeleted)
                    .OrderBy(x => x.Name)
                    .ToListAsync();

                ViewBag.StartDate = startDate?.ToString("yyyy-MM-dd");
                ViewBag.EndDate = endDate?.ToString("yyyy-MM-dd");
                ViewBag.CustomerId = customerId;
                ViewBag.Status = status?.ToString();

                var result = await query
                    .OrderByDescending(x => x.GeneratedDate)
                    .ToListAsync();

                return View(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while loading reports.");

                TempData["Error"] = "Something went wrong while loading reports.";

                ViewBag.Customers = new List<Customer>();

                return View(new List<MonthlyBill>());
            }
        }

        public async Task<IActionResult> ExportExcel(int month, int year)
        {
            try
            {
                if (month < 1 || month > 12)
                {
                    TempData["Error"] = "Please select valid month.";
                    return RedirectToAction(nameof(Index));
                }

                if (year < 2000 || year > 2100)
                {
                    TempData["Error"] = "Please enter valid year.";
                    return RedirectToAction(nameof(Index));
                }

                var bytes = await _excelExportService.ExportMonthlyReportAsync(
                    month,
                    year);

                return File(
                    bytes,
                    "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
                    $"MonthlyReport-{month}-{year}.xlsx");
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error while exporting monthly report. Month: {Month}, Year: {Year}",
                    month,
                    year);

                TempData["Error"] = "Something went wrong while exporting report.";

                return RedirectToAction(nameof(Index));
            }
        }
    }
}