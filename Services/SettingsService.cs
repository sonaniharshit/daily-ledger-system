using DailyLedgerSystem.Data;
using DailyLedgerSystem.Models;
using DailyLedgerSystem.ViewModels;
using Microsoft.EntityFrameworkCore;

namespace DailyLedgerSystem.Services
{
    public class SettingsService : ISettingsService
    {
        private readonly ApplicationDbContext _context;

        public SettingsService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<string> GetValueAsync(string key)
        {
            return await _context.Settings
                .Where(x => x.Key == key)
                .Select(x => x.Value)
                .FirstOrDefaultAsync() ?? string.Empty;
        }

        public async Task UpdateValueAsync(string key, string value)
        {
            var setting = await _context.Settings
                .FirstOrDefaultAsync(x => x.Key == key);

            if (setting == null)
            {
                setting = new Setting
                {
                    Key = key,
                    Value = value ?? string.Empty
                };

                _context.Settings.Add(setting);
            }
            else
            {
                setting.Value = value ?? string.Empty;
            }

            await _context.SaveChangesAsync();
        }

        public async Task<BusinessSettingsViewModel> GetBusinessSettingsAsync()
        {
            return new BusinessSettingsViewModel
            {
                BusinessName = await GetValueAsync("BusinessName"),
                BusinessMobile = await GetValueAsync("BusinessMobile"),
                BusinessAddress = await GetValueAsync("BusinessAddress"),
                BusinessEmail = await GetValueAsync("BusinessEmail"),
                BusinessLogo = await GetValueAsync("BusinessLogo")
            };
        }

        public async Task UpdateBusinessSettingsAsync(BusinessSettingsViewModel model)
        {
            await UpdateValueAsync("BusinessName", model.BusinessName);
            await UpdateValueAsync("BusinessMobile", model.BusinessMobile);
            await UpdateValueAsync("BusinessAddress", model.BusinessAddress);
            await UpdateValueAsync("BusinessEmail", model.BusinessEmail);
            await UpdateValueAsync("BusinessLogo", model.BusinessLogo ?? string.Empty);
        }
    }
}
