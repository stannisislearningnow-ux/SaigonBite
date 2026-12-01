namespace SaigonBite.Web.Data.Entities;

public sealed class TouristProfile
{
    public int UserId { get; set; }
    public string PassportNumber { get; set; } = "";
    public string Nationality { get; set; } = "";
}
