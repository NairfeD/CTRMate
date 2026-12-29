using System.Reflection;

namespace CTRMate.Application.Tests;

public class ArchitectureTests
{
    [Fact]
    public void Application_does_not_reference_outer_layers()
    {
        var references = Assembly.Load("CTRMate.Application")
            .GetReferencedAssemblies()
            .Select(reference => reference.Name);

        references.Should().NotContain(name =>
            name == "CTRMate.Infrastructure" ||
            name == "CTRMate.Api" ||
            name!.StartsWith("Microsoft.EntityFrameworkCore") ||
            name.StartsWith("Microsoft.AspNetCore"));
    }
}
