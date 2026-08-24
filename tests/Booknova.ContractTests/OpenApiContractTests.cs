using System.Text.Json;

namespace Booknova.ContractTests;

public sealed class OpenApiContractTests
{
    private static readonly string[] HttpMethods =
        ["get", "post", "put", "patch", "delete", "options", "head", "trace"];

    [Fact]
    public void ServiceOpenApiDocuments_FollowBooknovaConventions()
    {
        var contractFiles = Directory.GetFiles(
            Path.Combine(ContractTestPaths.RepositoryRoot, "src"),
            "*-v*.json",
            SearchOption.AllDirectories)
            .Where(path => path.Contains($"{Path.DirectorySeparatorChar}openapi{Path.DirectorySeparatorChar}"))
            .Where(path => !IsBuildArtifact(path))
            .ToArray();

        Assert.NotEmpty(contractFiles);

        var operationIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var contractFile in contractFiles)
        {
            using var document = JsonDocument.Parse(File.ReadAllText(contractFile));
            var root = document.RootElement;

            Assert.StartsWith("3.", root.GetProperty("openapi").GetString());
            Assert.False(string.IsNullOrWhiteSpace(root.GetProperty("info").GetProperty("title").GetString()));
            Assert.Matches("^v[1-9][0-9]*$", root.GetProperty("info").GetProperty("version").GetString()!);

            foreach (var path in root.GetProperty("paths").EnumerateObject())
            {
                Assert.StartsWith("/api/", path.Name);

                foreach (var operation in path.Value.EnumerateObject().Where(item => HttpMethods.Contains(item.Name)))
                {
                    var operationId = operation.Value.GetProperty("operationId").GetString();
                    Assert.False(string.IsNullOrWhiteSpace(operationId));
                    Assert.True(operationIds.Add(operationId!), $"Duplicate operationId '{operationId}'.");
                    Assert.NotEmpty(operation.Value.GetProperty("tags").EnumerateArray());
                    Assert.NotEmpty(operation.Value.GetProperty("responses").EnumerateObject());
                }
            }
        }
    }

    private static bool IsBuildArtifact(string path) =>
        path.Contains($"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}") ||
        path.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}");
}
