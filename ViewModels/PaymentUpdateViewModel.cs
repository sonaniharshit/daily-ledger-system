using DailyLedgerSystem.Models;
using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace DailyLedgerSystem.ViewModels
{
    public class PaymentUpdateViewModel
    {
        [Required(ErrorMessage = "Please select invoice.")]
        public int MonthlyBillId { get; set; }

        public List<SelectListItem> InvoiceList { get; set; } = new();

        [Required]
        public PaymentType PaymentType { get; set; } = PaymentType.FullPaid;

        public decimal PendingAmount { get; set; }

        public decimal Amount { get; set; }

        [Required]
        public DateTime PaymentDate { get; set; } = DateTime.Today;

        [Required]
        public string PaymentMode { get; set; } = "Cash";

        public string? Notes { get; set; }
    }
}