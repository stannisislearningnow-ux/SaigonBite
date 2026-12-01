using Microsoft.EntityFrameworkCore;
using SaigonBite.Web.Data;
using SaigonBite.Web.Data.Entities;
using SaigonBite.Web.Models;

namespace SaigonBite.Web.Services;

/// <summary>Persists the HeavyRain setting consumed by UC1 OrderService (FR17/BR5/BR17).</summary>
public sealed class SystemSettingsService
{
    private const string HeavyRainKey = "HeavyRain";
    private readonly SaigonBiteContext _db;
    public SystemSettingsService(SaigonBiteContext db) => _db = db;

    public async Task<HeavyRainSetting> GetHeavyRainAsync(CancellationToken ct = default)
    {
        var setting = await _db.SystemSettings.AsNoTracking()
            .SingleOrDefaultAsync(x => x.SettingKey == HeavyRainKey, ct);
        var enabled = setting is not null && bool.TryParse(setting.SettingValue, out var parsed) && parsed;
        return new HeavyRainSetting(enabled, setting?.UpdatedAt);
    }

    public async Task SetHeavyRainAsync(bool enabled, CancellationToken ct = default)
    {
        var setting = await _db.SystemSettings
            .SingleOrDefaultAsync(x => x.SettingKey == HeavyRainKey, ct);
        if (setting is null)
        {
            setting = new SystemSetting { SettingKey = HeavyRainKey };
            _db.SystemSettings.Add(setting);
        }
        setting.SettingValue = enabled ? "true" : "false";
        setting.UpdatedAt = VietnamTime.Now();
        await _db.SaveChangesAsync(ct);
    }
}
