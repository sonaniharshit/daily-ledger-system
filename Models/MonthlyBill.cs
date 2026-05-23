using System.ComponentModel.DataAnnotations.Schema;

namespace DailyLedgerSystem.Models
{
    public enum BillStatus
    {
        Unpaid = 1,
        PartialPaid = 2,
        Paid = 3
    }

    public enum PaymentType
    {
        FullPaid = 1,
        PartialPaid = 2
    }

    public class MonthlyBill
    {
        public int Id { get; set; }

        public string InvoiceNumber { get; set; } = string.Empty;
        public int CustomerId { get; set; }
        public Customer? Customer { get; set; }

        public int Month { get; set; }
        public int Year { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal TotalAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal PaidAmount { get; set; }

        [Column(TypeName = "decimal(18,2)")]
        public decimal PendingAmount { get; set; }

        public BillStatus Status { get; set; } = BillStatus.Unpaid;

        public DateTime GeneratedDate { get; set; } = DateTime.UtcNow;
        public DateTime? PaymentDate { get; set; }
        public string? PaymentMode { get; set; }
        public string? CreatedBy { get; set; }
        public DateTime CreatedDate { get; set; } = DateTime.UtcNow;

        public string? UpdatedBy { get; set; }
        public DateTime? UpdatedDate { get; set; }

        public bool IsDeleted { get; set; } = false;
        public string? DeletedBy { get; set; }
        public DateTime? DeletedDate { get; set; }

        public ICollection<Payment> Payments { get; set; } = new List<Payment>();
    }
}
