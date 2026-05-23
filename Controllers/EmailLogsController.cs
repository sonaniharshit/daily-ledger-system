using DailyLedgerSystem.Data;
using DailyLedgerSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DailyLedgerSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class EmailLogsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<EmailLogsController> _logger;

        public EmailLogsController(
            ApplicationDbContext context,
            ILogger<EmailLogsController> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                var logs = await _context.EmailLogs
                    .Include(x => x.Customer)
                    .Include(x => x.MonthlyBill)
                    .OrderByDescending(x => x.SentDate)
                    .ToListAsync();

                return View(logs);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while loading email logs.");

                TempData["Error"] = "Something went wrong while loading email logs.";

                return View(new List<EmailLog>());
            }
        }
    }
}