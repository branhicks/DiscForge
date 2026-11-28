using System;
using System.IO;

namespace DiscForge;

internal static class EngineLocator
{
    internal static string Resolve(string folder, string executable, string variable)
    {
        var bundled = Path.Combine(AppContext.BaseDirectory, "Engines", folder, executable);
        if (File.Exists(bundled)) return bundled;
        var configured = Environment.GetEnvironmentVariable(variable);
        if (!string.IsNullOrWhiteSpace(configured) && File.Exists(configured)) return configured;
        var adjacent = Path.Combine(AppContext.BaseDirectory, executable);
        if (File.Exists(adjacent)) return adjacent;
        return executable;
    }
}
