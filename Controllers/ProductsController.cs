using DailyLedgerSystem.Data;
using DailyLedgerSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DailyLedgerSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ProductsController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<ProductsController> _logger;

        public ProductsController(
            ApplicationDbContext context,
            ILogger<ProductsController> logger)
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
                var products = await _context.Products
                    .Where(x => !x.IsDeleted)
                    .OrderByDescending(x => x.Id)
                    .ToListAsync();

                return View(products);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while loading products.");

                TempData["Error"] = "Something went wrong while loading products.";

                return View(new List<Product>());
            }
        }

        public IActionResult Create()
        {
            try
            {
                return View();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while loading create product page.");

                TempData["Error"] = "Something went wrong while loading create page.";

                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Product product)
        {
            try
            {
                if (!ModelState.IsValid)
                    return View(product);

                var productExists = await _context.Products.AnyAsync(x =>
                    !x.IsDeleted &&
                    x.ProductName.ToLower() == product.ProductName.ToLower());

                if (productExists)
                {
                    ModelState.AddModelError(nameof(product.ProductName),
                        "Product name already exists.");

                    return View(product);
                }

                product.CreatedBy = GetCurrentUserId();
                product.CreatedDate = DateTime.UtcNow;
                product.IsDeleted = false;

                _context.Products.Add(product);

                await _context.SaveChangesAsync();

                TempData["Success"] = "Product added successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while creating product.");

                TempData["Error"] = "Something went wrong while adding product.";

                return View(product);
            }
        }

        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                var product = await _context.Products.FindAsync(id);

                if (product == null)
                {
                    TempData["Error"] = "Product not found.";
                    return RedirectToAction(nameof(Index));
                }

                return View(product);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error while loading edit product page. ProductId: {ProductId}",
                    id);

                TempData["Error"] = "Something went wrong while loading product.";

                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Product product)
        {
            try
            {
                if (!ModelState.IsValid)
                    return View(product);

                var existing = await _context.Products
                    .FirstOrDefaultAsync(x => x.Id == product.Id);

                if (existing == null)
                {
                    TempData["Error"] = "Product not found.";
                    return RedirectToAction(nameof(Index));
                }

                var duplicateProduct = await _context.Products.AnyAsync(x =>
                    !x.IsDeleted &&
                    x.Id != product.Id &&
                    x.ProductName.ToLower() == product.ProductName.ToLower());

                if (duplicateProduct)
                {
                    ModelState.AddModelError(nameof(product.ProductName),
                        "Product name already exists.");

                    return View(product);
                }

                existing.ProductName = product.ProductName;
                existing.DefaultPrice = product.DefaultPrice;
                existing.Status = product.Status;
                existing.UpdatedBy = GetCurrentUserId();
                existing.UpdatedDate = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                TempData["Success"] = "Product updated successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error while updating product. ProductId: {ProductId}",
                    product.Id);

                TempData["Error"] = "Something went wrong while updating product.";

                return View(product);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var product = await _context.Products.FindAsync(id);

                if (product == null)
                {
                    TempData["Error"] = "Product not found.";
                    return RedirectToAction(nameof(Index));
                }

                product.IsDeleted = true;
                product.DeletedBy = GetCurrentUserId();
                product.DeletedDate = DateTime.UtcNow;

                var hasDailyEntries = await _context.DailyEntries
                    .AnyAsync(x => x.ProductId == id);

                if (hasDailyEntries)
                {
                    TempData["Error"] =
                        "This product has daily entries, so it cannot be deleted.";

                    return RedirectToAction(nameof(Index));
                }

                await _context.SaveChangesAsync();

                TempData["Success"] = "Product deleted successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error while deleting product. ProductId: {ProductId}",
                    id);

                TempData["Error"] = "Something went wrong while deleting product.";

                return RedirectToAction(nameof(Index));
            }
        }
    }
}