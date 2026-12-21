using System.Xml.Linq;
using Xunit;

namespace Architecture.Tests;

public sealed class ProjectReferenceTests
{
    private static readonly string BackendRoot = FindBackendRoot();

    private static readonly string[] AllModules = ["Trips", "Conversations", "Users", "KB", "Feedback"];

    public static TheoryData<string> LayeredModules => new("Trips", "Conversations");

    [Theory]
    [MemberData(nameof(LayeredModules))]
    public void Domain_csproj_does_not_reference_EfCore_or_AspNetCore(string moduleName)
    {
        var references = ReadReferences(ProjectPath(moduleName, $"{moduleName}.Domain"));

        Assert.DoesNotContain(
            references,
            r => r.Contains("Microsoft.EntityFrameworkCore", StringComparison.OrdinalIgnoreCase)
                 || r.Contains("Microsoft.AspNetCore", StringComparison.OrdinalIgnoreCase)
                 || r.Contains("Npgsql", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [MemberData(nameof(LayeredModules))]
    public void Application_csproj_does_not_reference_Infrastructure_or_Api(string moduleName)
    {
        var references = ReadReferences(ProjectPath(moduleName, $"{moduleName}.Application"));

        Assert.DoesNotContain(references, r => r.Contains($"{moduleName}.Infrastructure", StringComparison.OrdinalIgnoreCase));
        Assert.DoesNotContain(references, r => r.Contains($"{moduleName}.Api", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [MemberData(nameof(LayeredModules))]
    public void Api_csproj_does_not_reference_Infrastructure(string moduleName)
    {
        var references = ReadReferences(ProjectPath(moduleName, $"{moduleName}.Api"));

        Assert.DoesNotContain(references, r => r.Contains($"{moduleName}.Infrastructure", StringComparison.OrdinalIgnoreCase));
    }

    [Theory]
    [InlineData("Trips")]
    [InlineData("Conversations")]
    [InlineData("Users")]
    [InlineData("KB")]
    [InlineData("Feedback")]
    public void Module_csproj_only_references_other_modules_Contracts(string moduleName)
    {
        var otherModules = AllModules.Where(name => name != moduleName).ToArray();

        foreach (var projectFile in Directory.GetFiles(Path.Combine(BackendRoot, "src", "Modules", moduleName), "*.csproj", SearchOption.AllDirectories))
        {
            foreach (var reference in ReadReferences(projectFile))
            {
                foreach (var other in otherModules)
                {
                    if (!reference.Contains($"{other}.", StringComparison.OrdinalIgnoreCase)
                        && !reference.Contains($"\\{other}\\", StringComparison.OrdinalIgnoreCase)
                        && !reference.Contains($"/{other}/", StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }

                    Assert.True(
                        reference.Contains($"{other}.Contracts", StringComparison.OrdinalIgnoreCase),
                        $"{Path.GetFileName(projectFile)} must only reference {other}.Contracts, found '{reference}'.");
                }
            }
        }
    }

    [Theory]
    [InlineData("Trips")]
    [InlineData("Conversations")]
    [InlineData("Users")]
    [InlineData("KB")]
    [InlineData("Feedback")]
    public void Contracts_csproj_has_no_project_or_framework_references(string moduleName)
    {
        var references = ReadReferences(ProjectPath(moduleName, $"{moduleName}.Contracts"));
        Assert.Empty(references);
    }

    [Theory]
    [MemberData(nameof(LayeredModules))]
    public void Only_Infrastructure_may_reference_Shared_AgentClient(string moduleName)
    {
        foreach (var layer in new[] { "Domain", "Application", "Api", "Contracts" })
        {
            var references = ReadReferences(ProjectPath(moduleName, $"{moduleName}.{layer}"));
            Assert.DoesNotContain(
                references,
                r => r.Contains("Shared.AgentClient", StringComparison.OrdinalIgnoreCase));
        }
    }

    [Theory]
    [InlineData("Users")]
    [InlineData("KB")]
    [InlineData("Feedback")]
    public void Thin_module_csproj_does_not_reference_Shared_AgentClient(string moduleName)
    {
        var projectFile = Path.Combine(BackendRoot, "src", "Modules", moduleName, moduleName, $"{moduleName}.csproj");
        var references = ReadReferences(projectFile);
        Assert.DoesNotContain(
            references,
            r => r.Contains("Shared.AgentClient", StringComparison.OrdinalIgnoreCase));

        var contracts = ReadReferences(ProjectPath(moduleName, $"{moduleName}.Contracts"));
        Assert.DoesNotContain(
            contracts,
            r => r.Contains("Shared.AgentClient", StringComparison.OrdinalIgnoreCase));
    }

    private static string ProjectPath(string moduleName, string projectName) =>
        Path.Combine(BackendRoot, "src", "Modules", moduleName, projectName, $"{projectName}.csproj");

    private static string[] ReadReferences(string projectFile)
    {
        Assert.True(File.Exists(projectFile), $"Missing project file: {projectFile}");
        var document = XDocument.Load(projectFile);
        return document
            .Descendants()
            .Where(e => e.Name.LocalName is "ProjectReference" or "PackageReference" or "FrameworkReference")
            .Select(e => (string?)e.Attribute("Include") ?? string.Empty)
            .Where(value => value.Length > 0)
            .ToArray();
    }

    private static string FindBackendRoot()
    {
        var directory = new DirectoryInfo(AppContext.BaseDirectory);
        while (directory is not null)
        {
            if (File.Exists(Path.Combine(directory.FullName, "EasyTravel.sln")))
            {
                return directory.FullName;
            }

            directory = directory.Parent;
        }

        throw new InvalidOperationException("Could not locate backend root containing EasyTravel.sln.");
    }
}
