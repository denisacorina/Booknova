using System.Xml.Linq;

namespace Booknova.ContractTests;

public sealed class ArchitectureBoundaryTests
{
    [Fact]
    public void SharedContracts_HasNoProjectOrPackageDependencies()
    {
        var projectPath = Path.Combine(
            ContractTestPaths.RepositoryRoot,
            "src",
            "Booknova.SharedContracts",
            "Booknova.SharedContracts.csproj");
        var project = XDocument.Load(projectPath);

        Assert.Empty(project.Descendants("ProjectReference"));
        Assert.Empty(project.Descendants("PackageReference"));
    }
}
