using System.Reflection;

namespace Shared.AgentClient;

public static class AssemblyReference
{
    public static readonly Assembly Assembly = typeof(AssemblyReference).Assembly;
}
