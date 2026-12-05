using System.Reflection;

namespace NexaIsland.Services;

public static class AppVersion
{
    public static string Informational { get; } =
        Assembly.GetEntryAssembly()?.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion
        ?? Assembly.GetEntryAssembly()?.GetName().Version?.ToString()
        ?? "0.0.0-unknown";

    public static string Display { get; } = Informational.Split('+', 2)[0];
}
