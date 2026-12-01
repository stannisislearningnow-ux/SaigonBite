namespace SaigonBite.Web.Data.Entities;

public sealed class Hub
{
    public int HubId { get; set; }
    public string Name { get; set; } = "";
    public string District { get; set; } = "";
    public string Address { get; set; } = "";
    public int Capacity { get; set; }
    public bool IsActive { get; set; }
}
