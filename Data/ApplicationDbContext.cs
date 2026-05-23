using DailyLedgerSystem.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DailyLedgerSystem.Data
{
    public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options)
        {
        }

        public DbSet<Customer> Customers => Set<Customer>();
        public DbSet<Product> Products => Set<Product>();
        public DbSet<DailyEntry> DailyEntries => Set<DailyEntry>();
        public DbSet<MonthlyBill> MonthlyBills => Set<MonthlyBill>();
        public DbSet<Payment> Payments => Set<Payment>();
        public DbSet<EmailLog> EmailLogs => Set<EmailLog>();
        public DbSet<Setting> Settings => Set<Setting>();

        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            builder.Entity<Customer>()
                .HasIndex(x => x.Mobile);

            builder.Entity<MonthlyBill>()
                .HasIndex(x => new { x.CustomerId, x.Month, x.Year })
                .IsUnique();

            builder.Entity<DailyEntry>()
                .Property(x => x.TotalAmount)
                .HasComputedColumnSql("[Quantity] * [Price]", stored: true);
        }
    }
}
