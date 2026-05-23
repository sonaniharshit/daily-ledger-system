using DailyLedgerSystem.Data;
using DailyLedgerSystem.Models;
using DailyLedgerSystem.Services;
using DailyLedgerSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DailyLedgerSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class MonthlyBillsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly IMonthlyBillService _billService;
        private readonly IEmailService _emailService;
        private readonly IPdfService _pdfService;
        private readonly ILogger<MonthlyBillsController> _logger;
        private readonly IAutoBillSchedulerService _autoBillSchedulerService;

        public MonthlyBillsController(
            ApplicationDbContext context,
            IMonthlyBillService billService,
            IEmailService emailService,
            IPdfService pdfService,
            ILogger<MonthlyBillsController> logger,
            IAutoBillSchedulerService autoBillSchedulerService)
        {
            _context = context;
            _billService = billService;
            _emailService = emailService;
            _pdfService = pdfService;
            _logger = logger;
            _autoBillSchedulerService = autoBillSchedulerService;
        }

        private string? GetCurrentUserId()
        {
            return User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                var bills = await _context.MonthlyBills
                    .Where(x => !x.IsDeleted)
                    .Include(x => x.Customer)
                    .OrderByDescending(x => x.Year)
                    .ThenByDescending(x => x.Month)
                    .ToListAsync();

                return View(bills);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while loading monthly bills.");

                TempData["Error"] = "Something went wrong while loading monthly bills.";

                return View(new List<MonthlyBill>());
            }
        }

        public async Task<IActionResult> Generate()
        {
            try
            {
                var model = new GenerateBillViewModel
                {
                    Month = DateTime.UtcNow.Month,
                    Year = DateTime.UtcNow.Year,
                    Customers = await GetCustomerDropdownAsync()
                };

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while loading generate bill page.");

                TempData["Error"] = "Something went wrong while loading generate bill page.";

                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Generate(GenerateBillViewModel model)
        {
            try
            {
                model.Customers = await GetCustomerDropdownAsync();

                if (!ModelState.IsValid)
                {
                    TempData["Error"] = "Please fill all required fields.";
                    return View(model);
                }

                var customerExists = await _context.Customers
                    .AnyAsync(x =>
                        x.Id == model.CustomerId &&
                        x.Status &&
                        !x.IsDeleted);

                if (!customerExists)
                {
                    ModelState.AddModelError(
                        nameof(model.CustomerId),
                        "Selected customer not found.");

                    TempData["Error"] = "Selected customer not found.";

                    return View(model);
                }

                var bill = await _billService.GenerateBillAsync(
                    model.CustomerId,
                    model.Month,
                    model.Year);

                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Monthly bill generated successfully.";

                return RedirectToAction(
                    nameof(Details),
                    new { id = bill.Id });
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error while generating monthly bill. CustomerId: {CustomerId}, Month: {Month}, Year: {Year}",
                    model.CustomerId,
                    model.Month,
                    model.Year);

                model.Customers = await GetCustomerDropdownAsync();

                TempData["Error"] = ex.Message;

                return View(model);
            }
        }

        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var model = await _billService.GetBillDetailAsync(id);

                if (model == null)
                {
                    TempData["Error"] = "Monthly bill not found.";
                    return RedirectToAction(nameof(Index));
                }

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error while loading monthly bill details. BillId: {BillId}",
                    id);

                TempData["Error"] =
                    "Something went wrong while loading monthly bill details.";

                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> DownloadPdf(int id)
        {
            try
            {
                var billExists = await _context.MonthlyBills
                    .AnyAsync(x => x.Id == id && !x.IsDeleted);

                if (!billExists)
                {
                    TempData["Error"] = "Monthly bill not found.";
                    return RedirectToAction(nameof(Index));
                }

                var bytes = await _pdfService
                    .GenerateMonthlyBillPdfAsync(id);

                return File(
                    bytes,
                    "application/pdf",
                    $"MonthlyBill-{id}.pdf");
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error while downloading monthly bill PDF. BillId: {BillId}",
                    id);

                TempData["Error"] =
                    "Something went wrong while downloading PDF.";

                return RedirectToAction(
                    nameof(Details),
                    new { id });
            }
        }

        public async Task<IActionResult> SendEmail(int id)
        {
            try
            {
                var bill = await _context.MonthlyBills
                    .FirstOrDefaultAsync(x =>
                        x.Id == id &&
                        !x.IsDeleted);

                if (bill == null)
                {
                    TempData["Error"] = "Monthly bill not found.";
                    return RedirectToAction(nameof(Index));
                }

                await _emailService.SendMonthlyBillEmailAsync(id);

                bill.UpdatedBy = GetCurrentUserId();
                bill.UpdatedDate = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Bill email sent successfully.";
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error while sending bill email. BillId: {BillId}",
                    id);

                TempData["Error"] =
                    "Email sending failed: " + ex.Message;
            }

            return RedirectToAction(
                nameof(Details),
                new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var bill = await _context.MonthlyBills
                    .Where(x => !x.IsDeleted)
                    .Include(x => x.Payments.Where(p => !p.IsDeleted))
                    .FirstOrDefaultAsync(x => x.Id == id);

                if (bill == null)
                {
                    TempData["Error"] = "Monthly bill not found.";
                    return RedirectToAction(nameof(Index));
                }

                if (bill.Payments.Any())
                {
                    TempData["Error"] =
                        "This bill has payment records, so it cannot be deleted.";

                    return RedirectToAction(nameof(Index));
                }

                var emailLogs = await _context.EmailLogs
                .Where(x => x.MonthlyBillId == id)
                .ToListAsync();

                if (emailLogs.Any())
                    _context.EmailLogs.RemoveRange(emailLogs);

                bill.IsDeleted = true;
                bill.DeletedBy = GetCurrentUserId();
                bill.DeletedDate = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                TempData["Success"] =
                    "Monthly bill deleted successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error while deleting monthly bill. BillId: {BillId}",
                    id);

                TempData["Error"] =
                    "Something went wrong while deleting monthly bill.";

                return RedirectToAction(nameof(Index));
            }
        }

        private async Task<List<SelectListItem>> GetCustomerDropdownAsync()
        {
            return await _context.Customers
                .Where(x =>
                    x.Status &&
                    !x.IsDeleted)
                .OrderBy(x => x.Name)
                .Select(x => new SelectListItem
                {
                    Value = x.Id.ToString(),
                    Text = x.Name
                })
                .ToListAsync();
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> RunAutoBilling()
        {
            try
            {
                var result = await _autoBillSchedulerService.GenerateMonthlyBillsAsync();

                if (result.TotalCustomers == 0)
                {
                    TempData["Info"] = $"No daily entries found for {result.Month}/{result.Year}. No bills generated.";
                }
                else
                {
                    TempData["Success"] =
                        $"Auto billing completed. Generated: {result.GeneratedBills}, Failed: {result.FailedBills}.";
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Manual auto billing failed.");
                TempData["Error"] = "Auto billing failed.";
            }

            return RedirectToAction(nameof(Index));
        }
    }
}