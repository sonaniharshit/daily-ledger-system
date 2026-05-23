using System.ComponentModel.DataAnnotations;

namespace DailyLedgerSystem.ViewModels
{
    public class RegisterViewModel
    {
        [Required(ErrorMessage = "Please enter full name")]
        public string FullName { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter email address")]
        [EmailAddress(ErrorMessage = "Enter valid email address.")]
        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter password")]
        [DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "Please enter confirm password")]
        [Compare(nameof(Password), ErrorMessage = "Password and confirm password does not match.")]
        [DataType(DataType.Password)]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
