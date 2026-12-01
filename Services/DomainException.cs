namespace SaigonBite.Web.Services;

public sealed class DomainException : Exception
{
    public DomainException(string message) : base(message) { }
}
