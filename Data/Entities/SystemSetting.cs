namespace SaigonBite.Web.Data.Entities;

public sealed class SystemSetting
{
    public string SettingKey { get; set; } = "";
    public string SettingValue { get; set; } = "";
    public DateTimeOffset UpdatedAt { get; set; }
}
