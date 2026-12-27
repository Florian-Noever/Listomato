using System.Reflection;

namespace Listomato.Data;

public static class AppVersion
{
    /// <summary>The version that runs, such as "1.2.0".</summary>
    public static string Current { get; } = typeof(AppVersion).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "";
}
