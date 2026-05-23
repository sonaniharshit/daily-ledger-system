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
    public class DailyEntriesController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<DailyEntriesController> _logger;

        public DailyEntriesController(
            ApplicationDbContext context,
            ILogger<DailyEntriesController> logger)
        {
            _context = context;
            _logger = logger;
        }

        private string? GetCurrentUserId()
        {
            return User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        }

        public async Task<IActionResult> Index()
        {
            try
            {
                var entries = await _context.DailyEntries
                    .Where(x => !x.IsDeleted)
                    .Include(x => x.Customer)
                    .Include(x => x.Product)
                    .OrderByDescending(x => x.EntryDate)
                    .ThenByDescending(x => x.Id)
                    .ToListAsync();

                return View(entries);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while loading daily entries.");
                TempData["Error"] = "Something went wrong while loading daily entries.";
                return View(new List<DailyEntry>());
            }
        }

        public async Task<IActionResult> Create()
        {
            try
            {
                return View(await BuildCreateModel());
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while loading create daily entry page.");
                TempData["Error"] = "Something went wrong while loading create page.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(DailyEntryCreateViewModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                    return View(await BuildCreateModel(model));

                var customerExists = await _context.Customers
                    .AnyAsync(x => x.Id == model.CustomerId && !x.IsDeleted && x.Status);

                if (!customerExists)
                {
                    ModelState.AddModelError(nameof(model.CustomerId), "Selected customer not found.");
                    return View(await BuildCreateModel(model));
                }

                var productExists = await _context.Products
                    .AnyAsync(x => x.Id == model.ProductId && !x.IsDeleted && x.Status);

                if (!productExists)
                {
                    ModelState.AddModelError(nameof(model.ProductId), "Selected product not found.");
                    return View(await BuildCreateModel(model));
                }

                var entry = new DailyEntry
                {
                    CustomerId = model.CustomerId,
                    ProductId = model.ProductId,
                    Quantity = model.Quantity,
                    Price = model.Price,
                    TotalAmount = model.Quantity * model.Price,
                    EntryDate = model.EntryDate,
                    Notes = model.Notes,
                    CreatedBy = GetCurrentUserId(),
                    CreatedDate = DateTime.UtcNow,
                    IsDeleted = false
                };

                _context.DailyEntries.Add(entry);
                await _context.SaveChangesAsync();

                var savedEntry = await _context.DailyEntries
                    .Where(x => !x.IsDeleted)
                    .Include(x => x.Customer)
                    .Include(x => x.Product)
                    .FirstOrDefaultAsync(x => x.Id == entry.Id);

                TempData["Success"] = "Daily entry added successfully.";

                if (savedEntry?.Customer != null)
                {
                    TempData["WhatsAppUrl"] = GenerateWhatsAppUrl(savedEntry);
                }

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while creating daily entry.");
                TempData["Error"] = "Something went wrong while adding daily entry.";
                return View(await BuildCreateModel(model));
            }
        }

        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                var entry = await _context.DailyEntries
                    .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);

                if (entry == null)
                {
                    TempData["Error"] = "Daily entry not found.";
                    return RedirectToAction(nameof(Index));
                }

                var model = new DailyEntryCreateViewModel
                {
                    CustomerId = entry.CustomerId,
                    ProductId = entry.ProductId,
                    Quantity = entry.Quantity,
                    Price = entry.Price,
                    EntryDate = entry.EntryDate,
                    Notes = entry.Notes
                };

                ViewBag.EntryId = id;

                return View(await BuildCreateModel(model));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while loading edit daily entry page. EntryId: {EntryId}", id);
                TempData["Error"] = "Something went wrong while loading entry.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(int id, DailyEntryCreateViewModel model)
        {
            try
            {
                if (!ModelState.IsValid)
                {
                    ViewBag.EntryId = id;
                    return View(await BuildCreateModel(model));
                }

                var entry = await _context.DailyEntries
                    .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);

                if (entry == null)
                {
                    TempData["Error"] = "Daily entry not found.";
                    return RedirectToAction(nameof(Index));
                }

                var customerExists = await _context.Customers
                    .AnyAsync(x => x.Id == model.CustomerId && !x.IsDeleted && x.Status);

                if (!customerExists)
                {
                    ViewBag.EntryId = id;
                    ModelState.AddModelError(nameof(model.CustomerId), "Selected customer not found.");
                    return View(await BuildCreateModel(model));
                }

                var productExists = await _context.Products
                    .AnyAsync(x => x.Id == model.ProductId && !x.IsDeleted && x.Status);

                if (!productExists)
                {
                    ViewBag.EntryId = id;
                    ModelState.AddModelError(nameof(model.ProductId), "Selected product not found.");
                    return View(await BuildCreateModel(model));
                }

                entry.CustomerId = model.CustomerId;
                entry.ProductId = model.ProductId;
                entry.Quantity = model.Quantity;
                entry.Price = model.Price;
                entry.TotalAmount = model.Quantity * model.Price;
                entry.EntryDate = model.EntryDate;
                entry.Notes = model.Notes;
                entry.UpdatedBy = GetCurrentUserId();
                entry.UpdatedDate = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                TempData["Success"] = "Daily entry updated successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while updating daily entry. EntryId: {EntryId}", id);
                TempData["Error"] = "Something went wrong while updating daily entry.";
                ViewBag.EntryId = id;
                return View(await BuildCreateModel(model));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var entry = await _context.DailyEntries
                    .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);

                if (entry == null)
                {
                    TempData["Error"] = "Daily entry not found.";
                    return RedirectToAction(nameof(Index));
                }

                entry.IsDeleted = true;
                entry.DeletedBy = GetCurrentUserId();
                entry.DeletedDate = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                TempData["Success"] = "Daily entry deleted successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while deleting daily entry. EntryId: {EntryId}", id);
                TempData["Error"] = "Something went wrong while deleting daily entry.";
                return RedirectToAction(nameof(Index));
            }
        }

        [HttpGet]
        public async Task<IActionResult> GetProductPrice(int productId)
        {
            try
            {
                var product = await _context.Products
                    .FirstOrDefaultAsync(x => x.Id == productId && !x.IsDeleted && x.Status);

                return Json(new
                {
                    price = product?.DefaultPrice ?? 0
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while getting product price. ProductId: {ProductId}", productId);
                return Json(new { price = 0 });
            }
        }

        private async Task<DailyEntryCreateViewModel> BuildCreateModel(DailyEntryCreateViewModel? model = null)
        {
            model ??= new DailyEntryCreateViewModel();

            model.Customers = await _context.Customers
                .Where(x => x.Status && !x.IsDeleted)
                .OrderBy(x => x.Name)
                .Select(x => new SelectListItem
                {
                    Value = x.Id.ToString(),
                    Text = x.Name
                })
                .ToListAsync();

            model.Products = await _context.Products
                .Where(x => x.Status && !x.IsDeleted)
                .OrderBy(x => x.ProductName)
                .Select(x => new SelectListItem
                {
                    Value = x.Id.ToString(),
                    Text = x.ProductName
                })
                .ToListAsync();

            return model;
        }

        private string GenerateWhatsAppUrl(DailyEntry entry)
        {
            try
            {
                var customerName = entry.Customer?.Name ?? "";
                var mobile = entry.Customer?.Mobile ?? "";
                var productName = entry.Product?.ProductName ?? "";
                var date = entry.EntryDate.ToString("dd-MM-yyyy");

                mobile = mobile.Replace("+", "")
                               .Replace(" ", "")
                               .Replace("-", "")
                               .Replace("(", "")
                               .Replace(")", "");

                if (mobile.Length == 10)
                    mobile = "91" + mobile;

                var message =
                    $"Hello {customerName}, your item entry has been added.%0A%0A" +
                    $"Date: {date}%0A" +
                    $"Item: {productName}%0A" +
                    $"Quantity: {entry.Quantity}%0A" +
                    $"Rate: ₹{entry.Price:0.00}%0A" +
                    $"Total: ₹{entry.TotalAmount:0.00}%0A%0A" +
                    $"Thank you.";

                return $"https://wa.me/{mobile}?text={message}";
            }
            catch
            {
                return "#";
            }
        }
    }
}