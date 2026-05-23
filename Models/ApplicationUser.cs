using Microsoft.AspNetCore.Identity;

namespace DailyLedgerSystem.Models
{
    public class ApplicationUser : IdentityUser
    {
        public string? FullName { get; set; }
    }
}
