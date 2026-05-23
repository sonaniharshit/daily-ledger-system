using DailyLedgerSystem.Services;
using DailyLedgerSystem.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DailyLedgerSystem.Controllers
{
    [Authorize(Roles = "Admin")]
    public class SettingsController : Controller
    {
        private readonly ISettingsService _settingsService;
        private readonly IWebHostEnvironment _environment;
        private readonly ILogger<SettingsController> _logger;

        public SettingsController(
            ISettingsService settingsService,
            IWebHostEnvironment environment,
            ILogger<SettingsController> logger)
        {
            _settingsService = settingsService;
            _environment = environment;
            _logger = logger;
        }

        public async Task<IActionResult> Business()
        {
            var model = await _settingsService.GetBusinessSettingsAsync();
            return View(model);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Business(BusinessSettingsViewModel model)
        {
            try
            {
                var oldSettings = await _settingsService.GetBusinessSettingsAsync();

                if (!ModelState.IsValid)
                {
                    model.BusinessLogo = oldSettings.BusinessLogo;
                    return View(model);
                }

                model.BusinessLogo = oldSettings.BusinessLogo;

                if (model.LogoFile != null && model.LogoFile.Length > 0)
                {
                    var allowedExtensions = new[] { ".png", ".jpg", ".jpeg" };
                    var extension = Path.GetExtension(model.LogoFile.FileName).ToLower();

                    if (!allowedExtensions.Contains(extension))
                    {
                        ModelState.AddModelError(nameof(model.LogoFile), "Only PNG, JPG and JPEG files are allowed.");
                        model.BusinessLogo = oldSettings.BusinessLogo;
                        return View(model);
                    }

                    var uploadsFolder = Path.Combine(
                        _environment.WebRootPath,
                        "uploads",
                        "business");

                    Directory.CreateDirectory(uploadsFolder);

                    var fileName = $"logo{extension}";
                    var filePath = Path.Combine(uploadsFolder, fileName);

                    using var stream = new FileStream(filePath, FileMode.Create);
                    await model.LogoFile.CopyToAsync(stream);

                    model.BusinessLogo = $"/uploads/business/{fileName}";
                }

                await _settingsService.UpdateBusinessSettingsAsync(model);

                TempData["Success"] = "Business settings updated successfully.";
                return RedirectToAction(nameof(Business));
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error while updating business settings.");
                TempData["Error"] = "Something went wrong while updating business settings.";

                return View(model);
            }
        }
    }
}