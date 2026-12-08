using System.Globalization;
using System.Runtime.CompilerServices;

namespace PoeHelper.Tests.Support;

public static class SnapshotSettings
{
    [ModuleInitializer]
    public static void Initialize()
    {
        // Snapshots hold Russian UI text and numbers: pin the culture so CI machines produce the same output.
        var russian = CultureInfo.GetCultureInfo("ru-RU");
        (CultureInfo.DefaultThreadCurrentCulture, CultureInfo.DefaultThreadCurrentUICulture) = (russian, russian);
        (CultureInfo.CurrentCulture, CultureInfo.CurrentUICulture) = (russian, russian);
        Verifier.DerivePathInfo((_, projectDirectory, type, method) =>
            new PathInfo(Path.Combine(projectDirectory, "Snapshots"), type.Name, method.Name));
        if (Environment.GetEnvironmentVariable("ACCEPT_SNAPSHOTS") == "1")
            VerifierSettings.AutoVerify();
    }
}
