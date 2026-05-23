using System.ComponentModel.DataAnnotations;

namespace DailyLedgerSystem.ViewModels
{
    public class BusinessSettingsViewModel
    {
        [Required(ErrorMessage = "Business name is required.")]
        public string BusinessName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Business mobile is required.")]
        public string BusinessMobile { get; set; } = string.Empty;

        [Required(ErrorMessage = "Business address is required.")]
        public string BusinessAddress { get; set; } = string.Empty;

        [Required(ErrorMessage = "Business email is required.")]
        [EmailAddress(ErrorMessage = "Enter valid business email.")]
        public string BusinessEmail { get; set; } = string.Empty;

        public string? BusinessLogo { get; set; }

        public IFormFile? LogoFile { get; set; }
    }
}
