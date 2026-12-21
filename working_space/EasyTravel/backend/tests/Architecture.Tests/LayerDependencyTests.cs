using NetArchTest.Rules;
using Xunit;

namespace Architecture.Tests;

public sealed class LayerDependencyTests
{
    public static TheoryData<string> LayeredModuleNames =>
        new(Modules.Layered.Select(m => m.Name));

    [Theory]
    [MemberData(nameof(LayeredModuleNames))]
    public void Domain_does_not_depend_on_EfCore_or_AspNetCore(string moduleName)
    {
        var module = Modules.Layered.Single(m => m.Name == moduleName);

        var result = Types.InAssembly(module.Domain)
            .ShouldNot()
            .HaveDependencyOnAny("Microsoft.EntityFrameworkCore", "Microsoft.AspNetCore")
            .GetResult();

        Assert.True(result.IsSuccessful, $"Domain of {moduleName} must not depend on EF Core or ASP.NET Core.");
    }

    [Theory]
    [MemberData(nameof(LayeredModuleNames))]
    public void Domain_does_not_depend_on_Application_Infrastructure_Api(string moduleName)
    {
        var module = Modules.Layered.Single(m => m.Name == moduleName);

        var result = Types.InAssembly(module.Domain)
            .ShouldNot()
            .HaveDependencyOnAny(
                $"{moduleName}.Application",
                $"{moduleName}.Infrastructure",
                $"{moduleName}.Api")
            .GetResult();

        Assert.True(result.IsSuccessful, $"Domain of {moduleName} must not depend on outer layers.");
    }

    [Theory]
    [MemberData(nameof(LayeredModuleNames))]
    public void Application_does_not_depend_on_Infrastructure_or_Api(string moduleName)
    {
        var module = Modules.Layered.Single(m => m.Name == moduleName);

        var result = Types.InAssembly(module.Application)
            .ShouldNot()
            .HaveDependencyOnAny($"{moduleName}.Infrastructure", $"{moduleName}.Api")
            .GetResult();

        Assert.True(result.IsSuccessful, $"Application of {moduleName} must not depend on Infrastructure or Api.");
    }

    [Theory]
    [MemberData(nameof(LayeredModuleNames))]
    public void Api_does_not_depend_on_Infrastructure(string moduleName)
    {
        var module = Modules.Layered.Single(m => m.Name == moduleName);

        var result = Types.InAssembly(module.Api)
            .ShouldNot()
            .HaveDependencyOnAny($"{moduleName}.Infrastructure")
            .GetResult();

        Assert.True(result.IsSuccessful, $"Api of {moduleName} must not depend on Infrastructure.");
    }

    [Theory]
    [MemberData(nameof(LayeredModuleNames))]
    public void Domain_Application_Api_do_not_depend_on_Shared_AgentClient(string moduleName)
    {
        var module = Modules.Layered.Single(m => m.Name == moduleName);

        foreach (var assembly in new[] { module.Domain, module.Application, module.Api })
        {
            var result = Types.InAssembly(assembly)
                .ShouldNot()
                .HaveDependencyOnAny("Shared.AgentClient")
                .GetResult();

            Assert.True(
                result.IsSuccessful,
                $"{assembly.GetName().Name} must not depend on Shared.AgentClient.");
        }
    }

    [Theory]
    [InlineData("Users")]
    [InlineData("KB")]
    [InlineData("Feedback")]
    public void Thin_modules_do_not_depend_on_Shared_AgentClient(string moduleName)
    {
        var module = Modules.All.Single(m => m.Name == moduleName);

        foreach (var assembly in module.Assemblies.Append(module.Contracts))
        {
            var result = Types.InAssembly(assembly)
                .ShouldNot()
                .HaveDependencyOnAny("Shared.AgentClient")
                .GetResult();

            Assert.True(
                result.IsSuccessful,
                $"{assembly.GetName().Name} must not depend on Shared.AgentClient.");
        }
    }
}
