using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using SaigonBite.Web.Controllers;
using Xunit;

namespace SaigonBite.UC1.Tests;

public sealed class BrowseAuthorizationTests
{
    [Fact]
    public void Browse_controller_requires_a_signed_in_customer_role()
    {
        var authorization = typeof(BrowseController)
            .GetCustomAttribute<AuthorizeAttribute>(inherit: true);

        Assert.NotNull(authorization);
        Assert.Equal("LocalCustomer,ForeignTourist", authorization!.Roles);
    }

    [Fact]
    public void Browse_index_does_not_allow_anonymous_access()
    {
        var index = typeof(BrowseController).GetMethod(nameof(BrowseController.Index));

        Assert.NotNull(index);
        Assert.Null(index!.GetCustomAttribute<AllowAnonymousAttribute>(inherit: true));
    }
}
