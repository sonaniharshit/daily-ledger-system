using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace DailyLedgerSystem.ViewModels
{
    public class DailyEntryCreateViewModel
    {
        [Range(1, int.MaxValue, ErrorMessage = "Please select customer")]
        public int CustomerId { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Please select product")]
        public int ProductId { get; set; }

        [Required(ErrorMessage = "Please enter quantity")]
        [Range(0.01, 999999, ErrorMessage = "Quantity must be greater than 0")]
        public decimal Quantity { get; set; } = 1;

        [Required(ErrorMessage = "Please enter price")]
        //[Range(0.01, 999999, ErrorMessage = "Price must be greater than 0")]
        public decimal Price { get; set; }

        [Required(ErrorMessage = "Please select entry date")]
        public DateTime EntryDate { get; set; } = DateTime.Today;

        public string? Notes { get; set; }

        public List<SelectListItem> Customers { get; set; } = new();

        public List<SelectListItem> Products { get; set; } = new();
    }
}
