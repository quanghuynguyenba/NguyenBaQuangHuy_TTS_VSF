using Xunit;

namespace Architecture.Tests;

public sealed class ModuleBoundaryTests
{
    public static TheoryData<string, string> ModulePairs
    {
        get
        {
            var data = new TheoryData<string, string>();
            foreach (var source in Modules.All)
            {
                foreach (var target in Modules.All)
                {
                    if (source.Name != target.Name)
                    {
                        data.Add(source.Name, target.Name);
                    }
                }
            }

            return data;
        }
    }

    [Theory]
    [MemberData(nameof(ModulePairs))]
    public void Module_only_depends_on_other_modules_Contracts(string sourceName, string targetName)
    {
        var source = Modules.All.Single(m => m.Name == sourceName);
        var target = Modules.All.Single(m => m.Name == targetName);
        var forbiddenAssemblies = target.Assemblies
            .Select(a => a.GetName().Name!)
            .ToArray();

        foreach (var assembly in source.Assemblies)
        {
            var referencedNames = assembly.GetReferencedAssemblies()
                .Select(r => r.Name)
                .Where(n => n is not null)
                .ToHashSet(StringComparer.Ordinal);

            var violations = forbiddenAssemblies
                .Where(referencedNames.Contains)
                .ToArray();

            Assert.True(
                violations.Length == 0,
                $"{assembly.GetName().Name} must only reference {targetName}.Contracts, not internal assemblies of {targetName}: {string.Join(", ", violations)}.");
        }
    }
}
