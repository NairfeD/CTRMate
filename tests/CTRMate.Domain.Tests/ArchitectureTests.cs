using System.Reflection;

namespace CTRMate.Domain.Tests;

public class ArchitectureTests
{
    [Fact]
    public void Domain_references_only_the_base_class_library()
    {
        var references = Assembly.Load("CTRMate.Domain")
            .GetReferencedAssemblies()
            .Select(reference => reference.Name);

        references.Should().OnlyContain(name => name!.StartsWith("System."));
    }
}
