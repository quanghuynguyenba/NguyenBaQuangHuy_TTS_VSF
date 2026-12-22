using NetArchTest.Rules;
using Xunit;

namespace Architecture.Tests;

public sealed class ThinModuleLayerTests
{
    [Theory]
    [InlineData("Users")]
    [InlineData("KB")]
    public void Thin_module_Domain_does_not_depend_on_EfCore_AspNetCore_or_outer_layers(string moduleName)
    {
        var assembly = Modules.All.Single(m => m.Name == moduleName).Assemblies.Single();
        var domainTypes = Types.InAssembly(assembly).That().ResideInNamespace($"{moduleName}.Domain");

        Assert.NotEmpty(domainTypes.GetTypes());

        var result = domainTypes
            .ShouldNot()
            .HaveDependencyOnAny(
                "Microsoft.EntityFrameworkCore",
                "Microsoft.AspNetCore",
                $"{moduleName}.Application",
                $"{moduleName}.Infrastructure",
                $"{moduleName}.Api")
            .GetResult();

        Assert.True(result.IsSuccessful, $"{moduleName}.Domain must not depend on EF Core, ASP.NET Core, or outer layers.");
    }

    [Theory]
    [InlineData("Users")]
    [InlineData("KB")]
    public void Thin_module_Application_does_not_depend_on_EfCore_AspNetCore_Infrastructure_or_Api(string moduleName)
    {
        var assembly = Modules.All.Single(m => m.Name == moduleName).Assemblies.Single();
        var appTypes = Types.InAssembly(assembly).That().ResideInNamespace($"{moduleName}.Application");

        Assert.NotEmpty(appTypes.GetTypes());

        var result = appTypes
            .ShouldNot()
            .HaveDependencyOnAny(
                "Microsoft.EntityFrameworkCore",
                "Microsoft.AspNetCore",
                $"{moduleName}.Infrastructure",
                $"{moduleName}.Api")
            .GetResult();

        Assert.True(result.IsSuccessful, $"{moduleName}.Application must not depend on EF Core, ASP.NET Core, Infrastructure, or Api.");
    }
}
