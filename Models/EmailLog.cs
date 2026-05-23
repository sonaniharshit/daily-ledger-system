namespace DailyLedgerSystem.Models
{
    public class EmailLog
    {
        public int Id { get; set; }
        public int? CustomerId { get; set; }
        public Customer? Customer { get; set; }
        public int? MonthlyBillId { get; set; }
        public MonthlyBill? MonthlyBill { get; set; }
        public string ToEmail { get; set; } = string.Empty;
        public string Subject { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
        public bool IsSent { get; set; }
        public string? ErrorMessage { get; set; }
        public DateTime SentDate { get; set; } = DateTime.UtcNow;
    }
}
