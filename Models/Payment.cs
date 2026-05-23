using System.ComponentModel.DataAnnotations.Schema;

namespace DailyLedgerSystem.Models
{
    public class Payment
    {
        public int Id { get; set; }

        public int MonthlyBillId { get; set; }
        public MonthlyBill? MonthlyBill { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal Amount { get; set; }

        public DateTime PaymentDate { get; set; } = DateTime.Today;

        public string PaymentMode { get; set; } = "Cash";

        public string? Notes { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        public string? UpdatedBy { get; set; }
        public DateTime? UpdatedDate { get; set; }

        public bool IsDeleted { get; set; } = false;
        public string? DeletedBy { get; set; }
        public DateTime? DeletedDate { get; set; }
    }
}
