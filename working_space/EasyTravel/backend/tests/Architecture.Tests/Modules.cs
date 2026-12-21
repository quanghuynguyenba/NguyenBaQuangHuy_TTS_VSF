using System.Reflection;

namespace Architecture.Tests;

internal sealed record ModuleDefinition(string Name, Assembly[] Assemblies, Assembly Contracts);

internal sealed record LayeredModuleDefinition(
    string Name,
    Assembly Domain,
    Assembly Application,
    Assembly Infrastructure,
    Assembly Api);

internal static class Modules
{
    public static readonly LayeredModuleDefinition[] Layered =
    [
        new(
            "Trips",
            Trips.Domain.AssemblyReference.Assembly,
            Trips.Application.AssemblyReference.Assembly,
            Trips.Infrastructure.AssemblyReference.Assembly,
            Trips.Api.AssemblyReference.Assembly),
        new(
            "Conversations",
            Conversations.Domain.AssemblyReference.Assembly,
            Conversations.Application.AssemblyReference.Assembly,
            Conversations.Infrastructure.AssemblyReference.Assembly,
            Conversations.Api.AssemblyReference.Assembly),
    ];

    public static readonly ModuleDefinition[] All =
    [
        new(
            "Trips",
            [
                Trips.Domain.AssemblyReference.Assembly,
                Trips.Application.AssemblyReference.Assembly,
                Trips.Infrastructure.AssemblyReference.Assembly,
                Trips.Api.AssemblyReference.Assembly,
            ],
            Trips.Contracts.AssemblyReference.Assembly),
        new(
            "Conversations",
            [
                Conversations.Domain.AssemblyReference.Assembly,
                Conversations.Application.AssemblyReference.Assembly,
                Conversations.Infrastructure.AssemblyReference.Assembly,
                Conversations.Api.AssemblyReference.Assembly,
            ],
            Conversations.Contracts.AssemblyReference.Assembly),
        new("Users", [Users.AssemblyReference.Assembly], Users.Contracts.AssemblyReference.Assembly),
        new("KB", [KB.AssemblyReference.Assembly], KB.Contracts.AssemblyReference.Assembly),
        new("Feedback", [Feedback.AssemblyReference.Assembly], Feedback.Contracts.AssemblyReference.Assembly),
    ];
}
