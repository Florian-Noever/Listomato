using System.Reflection;

namespace Listomato.Data;

public static class AppVersion
{
    /// <summary>The version of builds that were given none, such as development builds.</summary>
    public const string Unreleased = "0.0.0";

    /// <summary>The version that runs, such as "1.2.0".</summary>
    public static string Current { get; } = typeof(AppVersion).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? Unreleased;
}
