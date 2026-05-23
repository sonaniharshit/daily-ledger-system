using DailyLedgerSystem.Data;
using DailyLedgerSystem.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace DailyLedgerSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class CustomersController : Controller
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<CustomersController> _logger;

        public CustomersController(
            ApplicationDbContext context,
            ILogger<CustomersController> logger)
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
                var customers = await _context.Customers
                    .Where(x => !x.IsDeleted)
                    .OrderByDescending(x => x.Id)
                    .ToListAsync();

                return View(customers);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while loading customers.");

                TempData["Error"] = "Something went wrong while loading customers.";

                return View(new List<Customer>());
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
                _logger.LogError(ex, "Error while loading create customer page.");

                TempData["Error"] = "Something went wrong while loading create page.";

                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(Customer customer)
        {
            try
            {
                if (!ModelState.IsValid)
                    return View(customer);

                var duplicateMobile = await _context.Customers.AnyAsync(x =>
                    !x.IsDeleted &&
                    x.Mobile == customer.Mobile);

                if (duplicateMobile)
                {
                    ModelState.AddModelError(nameof(customer.Mobile), "Mobile number already exists.");
                    return View(customer);
                }

                if (!string.IsNullOrWhiteSpace(customer.Email))
                {
                    var duplicateEmail = await _context.Customers.AnyAsync(x =>
                        !x.IsDeleted &&
                        x.Email == customer.Email);

                    if (duplicateEmail)
                    {
                        ModelState.AddModelError(nameof(customer.Email), "Email already exists.");
                        return View(customer);
                    }
                }

                customer.CreatedBy = GetCurrentUserId();
                customer.CreatedDate = DateTime.UtcNow;
                customer.IsDeleted = false;

                _context.Customers.Add(customer);
                await _context.SaveChangesAsync();

                TempData["Success"] = "Customer added successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while creating customer.");
                TempData["Error"] = "Something went wrong while adding customer.";
                return View(customer);
            }
        }

        public async Task<IActionResult> Edit(int id)
        {
            try
            {
                var customer = await _context.Customers
                    .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);

                if (customer == null)
                {
                    TempData["Error"] = "Customer not found.";
                    return RedirectToAction(nameof(Index));
                }

                return View(customer);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error while loading edit customer page. CustomerId: {CustomerId}",
                    id);

                TempData["Error"] = "Something went wrong while loading customer.";

                return RedirectToAction(nameof(Index));
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(Customer customer)
        {
            try
            {
                if (!ModelState.IsValid)
                    return View(customer);

                var existing = await _context.Customers
                    .FirstOrDefaultAsync(x => x.Id == customer.Id && !x.IsDeleted);

                if (existing == null)
                {
                    TempData["Error"] = "Customer not found.";
                    return RedirectToAction(nameof(Index));
                }

                var duplicateMobile = await _context.Customers.AnyAsync(x =>
                    !x.IsDeleted &&
                    x.Id != customer.Id &&
                    x.Mobile == customer.Mobile);

                if (duplicateMobile)
                {
                    ModelState.AddModelError(nameof(customer.Mobile), "Mobile number already exists.");
                    return View(customer);
                }

                if (!string.IsNullOrWhiteSpace(customer.Email))
                {
                    var duplicateEmail = await _context.Customers.AnyAsync(x =>
                        !x.IsDeleted &&
                        x.Id != customer.Id &&
                        x.Email == customer.Email);

                    if (duplicateEmail)
                    {
                        ModelState.AddModelError(nameof(customer.Email), "Email already exists.");
                        return View(customer);
                    }
                }

                existing.Name = customer.Name;
                existing.Mobile = customer.Mobile;
                existing.Email = customer.Email;
                existing.Address = customer.Address;
                existing.Status = customer.Status;
                existing.UpdatedBy = GetCurrentUserId();
                existing.UpdatedDate = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                TempData["Success"] = "Customer updated successfully.";
                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while updating customer. CustomerId: {CustomerId}", customer.Id);
                TempData["Error"] = "Something went wrong while updating customer.";
                return View(customer);
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(int id)
        {
            try
            {
                var customer = await _context.Customers
                    .FirstOrDefaultAsync(x => x.Id == id && !x.IsDeleted);

                if (customer == null)
                {
                    TempData["Error"] = "Customer not found.";
                    return RedirectToAction(nameof(Index));
                }

                customer.IsDeleted = true;
                customer.DeletedBy = GetCurrentUserId();
                customer.DeletedDate = DateTime.UtcNow;

                await _context.SaveChangesAsync();

                TempData["Success"] = "Customer deleted successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error while deleting customer. CustomerId: {CustomerId}",
                    id);

                TempData["Error"] = "Something went wrong while deleting customer.";

                return RedirectToAction(nameof(Index));
            }
        }

        public async Task<IActionResult> Details(int id)
        {
            try
            {
                var customer = await _context.Customers
                    .Where(x => !x.IsDeleted)
                    .Include(x => x.DailyEntries.Where(d => !d.IsDeleted))
                        .ThenInclude(x => x.Product)
                    .FirstOrDefaultAsync(x => x.Id == id);

                if (customer == null)
                    return Content("Customer not found.");

                return PartialView("_CustomerDetailPartial", customer);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Error while loading customer details. CustomerId: {CustomerId}",
                    id);

                return Content("Something went wrong while loading customer details.");
            }
        }
    }
}