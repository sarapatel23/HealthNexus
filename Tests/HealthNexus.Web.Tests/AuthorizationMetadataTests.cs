using System.Reflection;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Routing;

namespace HealthNexus.Web.Tests;

public class AuthorizationMetadataTests
{
    [Fact]
    public void RoutedPagesHaveExplicitFailClosedRoleRules()
    {
        var routedPages = typeof(HealthNexus.App).Assembly
            .GetTypes()
            .Where(type =>
                typeof(IComponent).IsAssignableFrom(type) &&
                type.GetCustomAttributes<RouteAttribute>().Any())
            .ToList();

        Assert.NotEmpty(routedPages);

        var anonymousPageNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "Index",
            "Login"
        };
        Assert.Equal(
            anonymousPageNames.OrderBy(name => name),
            routedPages
                .Where(type => type.GetCustomAttribute<AllowAnonymousAttribute>() is not null)
                .Select(type => type.Name)
                .OrderBy(name => name));

        var doctorPageNames = new HashSet<string>(StringComparer.Ordinal)
        {
            "Appointments",
            "Dashboard",
            "MedicalRecords",
            "PatientDetails",
            "Patients",
            "Treatments"
        };

        foreach (var page in routedPages)
        {
            if (anonymousPageNames.Contains(page.Name))
            {
                Assert.Null(page.GetCustomAttribute<AuthorizeAttribute>());
                Assert.NotNull(page.GetCustomAttribute<AllowAnonymousAttribute>());
                continue;
            }

            var authorization = page.GetCustomAttribute<AuthorizeAttribute>();
            Assert.NotNull(authorization);
            Assert.Equal(
                page.Name switch
                {
                    "NurseWorkspace" => "Nurse",
                    _ when doctorPageNames.Contains(page.Name) => "Admin,Doctor",
                    _ => "Admin"
                },
                authorization.Roles);
        }
    }
}
