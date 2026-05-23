using DailyLedgerSystem.Models;
using DailyLedgerSystem.Services;
using DailyLedgerSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace DailyLedgerSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class PaymentsController : Controller
    {
        private readonly IMonthlyBillService _billService;
        private readonly ILogger<PaymentsController> _logger;

        public PaymentsController(
            IMonthlyBillService billService,
            ILogger<PaymentsController> logger)
        {
            _billService = billService;
            _logger = logger;
        }

        private string? GetCurrentUserId()
        {
            return User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
        }

        private async Task<List<SelectListItem>> LoadInvoiceListAsync()
        {
            var bills = await _billService.GetPendingBillsAsync();

            return bills.Select(x => new SelectListItem
            {
                Value = x.Id.ToString(),
                Text = $"{x.InvoiceNumber} - {x.Customer?.Name} - Pending ₹{x.PendingAmount}"
            }).ToList();
        }

        public async Task<IActionResult> Update(int? billId)
        {
            try
            {
                var model = new PaymentUpdateViewModel
                {
                    PaymentDate = DateTime.Today,
                    PaymentMode = "Cash",
                    PaymentType = PaymentType.FullPaid,
                    InvoiceList = await LoadInvoiceListAsync()
                };

                if (billId.HasValue)
                {
                    var billDetail = await _billService.GetBillDetailAsync(billId.Value);

                    if (billDetail == null || billDetail.Bill.IsDeleted)
                    {
                        TempData["Error"] = "Monthly bill not found.";
                        return RedirectToAction("Index", "MonthlyBills");
                    }

                    model.MonthlyBillId = billId.Value;
                    model.PendingAmount = billDetail.Bill.PendingAmount;
                    model.Amount = billDetail.Bill.PendingAmount;
                }

                return View(model);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while loading payment update page.");
                TempData["Error"] = "Something went wrong while loading payment page.";
                return RedirectToAction("Index", "MonthlyBills");
            }
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Update(PaymentUpdateViewModel model)
        {
            try
            {
                var billDetail = await _billService.GetBillDetailAsync(model.MonthlyBillId);

                if (billDetail == null || billDetail.Bill.IsDeleted)
                {
                    TempData["Error"] = "Please select valid invoice.";
                    model.InvoiceList = await LoadInvoiceListAsync();
                    return View(model);
                }

                var pendingAmount = billDetail.Bill.PendingAmount;
                model.PendingAmount = pendingAmount;

                if (pendingAmount <= 0)
                {
                    ModelState.AddModelError("", "This invoice is already fully paid.");
                }

                if (model.PaymentType == PaymentType.FullPaid)
                {
                    model.Amount = pendingAmount;
                }
                else
                {
                    if (model.Amount <= 0 || model.Amount > pendingAmount)
                    {
                        ModelState.AddModelError(nameof(model.Amount), "Enter valid partial payment amount.");
                    }
                }

                if (!ModelState.IsValid)
                {
                    model.InvoiceList = await LoadInvoiceListAsync();
                    return View(model);
                }

                await _billService.UpdatePaymentAsync(
                    model.MonthlyBillId,
                    model.Amount,
                    model.PaymentDate,
                    model.PaymentMode,
                    model.Notes,
                    GetCurrentUserId());

                TempData["Success"] = model.PaymentType == PaymentType.FullPaid
                    ? "Full payment updated successfully."
                    : "Partial payment updated successfully.";

                return RedirectToAction("Details", "MonthlyBills", new { id = model.MonthlyBillId });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while updating payment. BillId: {BillId}", model.MonthlyBillId);
                TempData["Error"] = ex.Message;

                model.InvoiceList = await LoadInvoiceListAsync();
                return View(model);
            }
        }
    }
}