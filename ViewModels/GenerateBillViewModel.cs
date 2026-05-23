using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace DailyLedgerSystem.ViewModels;

public class GenerateBillViewModel
{
    [Required(ErrorMessage = "Please select customer.")]
    [Range(1, int.MaxValue, ErrorMessage = "Please select customer.")]
    public int CustomerId { get; set; }

    [Required(ErrorMessage = "Please select month.")]
    [Range(1, 12, ErrorMessage = "Invalid month.")]
    public int Month { get; set; }

    [Required(ErrorMessage = "Please enter year.")]
    [Range(2000, 2100, ErrorMessage = "Invalid year.")]
    public int Year { get; set; }

    public List<SelectListItem> Customers { get; set; } = new();
}