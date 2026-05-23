using DailyLedgerSystem.ViewModels;

namespace DailyLedgerSystem.Services
{
    public interface ISettingsService
    {
        Task<string> GetValueAsync(string key);
        Task UpdateValueAsync(string key, string value);
        Task<BusinessSettingsViewModel> GetBusinessSettingsAsync();
        Task UpdateBusinessSettingsAsync(BusinessSettingsViewModel model);
    }
}
