namespace SaigonBite.Web.Data.Entities;

public sealed class User
{
    public int UserId { get; set; }
    public string Role { get; set; } = "";
    public string DisplayName { get; set; } = "";
    public string? Email { get; set; }
    public string PasswordHash { get; set; } = "";
    public bool IsActive { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
}
