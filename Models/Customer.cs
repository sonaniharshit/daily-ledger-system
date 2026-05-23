using System.ComponentModel.DataAnnotations;

namespace DailyLedgerSystem.Models
{
    public class Customer
    {
        public int Id { get; set; }

        [Required(ErrorMessage = "Please enter customer name.")]
        [StringLength(100)]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter mobile number.")]
        [RegularExpression(@"^[0-9]{10}$", ErrorMessage = "Please enter valid 10 digit mobile number.")]
        public string Mobile { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter email address.")]
        [EmailAddress(ErrorMessage = "Please enter valid email address.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter address.")]
        [StringLength(500)]
        public string Address { get; set; } = string.Empty;

        public bool Status { get; set; } = true;

        public string? CreatedBy { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        public string? UpdatedBy { get; set; }
        public DateTime? UpdatedDate { get; set; }

        public bool IsDeleted { get; set; } = false;
        public string? DeletedBy { get; set; }
        public DateTime? DeletedDate { get; set; }

        public ICollection<DailyEntry> DailyEntries { get; set; } = new List<DailyEntry>();
        public ICollection<MonthlyBill> MonthlyBills { get; set; } = new List<MonthlyBill>();
    }
}
