namespace SaigonBite.Web.Services;

public static class VietnamTime
{
    public static DateTimeOffset Now()
    {
        TimeZoneInfo zone;
        try { zone = TimeZoneInfo.FindSystemTimeZoneById("SE Asia Standard Time"); } // Windows
        catch (TimeZoneNotFoundException)
        {
            try { zone = TimeZoneInfo.FindSystemTimeZoneById("Asia/Ho_Chi_Minh"); } // Linux/macOS
            catch (TimeZoneNotFoundException) { zone = TimeZoneInfo.CreateCustomTimeZone("UTC+7", TimeSpan.FromHours(7), "UTC+7", "UTC+7"); }
        }
        return TimeZoneInfo.ConvertTime(DateTimeOffset.UtcNow, zone);
    }
}
