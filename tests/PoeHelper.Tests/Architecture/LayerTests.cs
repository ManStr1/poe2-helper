using System.Reflection;

namespace PoeHelper.Tests.Architecture;

public class LayerTests
{
    private static readonly Assembly Domain = typeof(CraftItem).Assembly;
    private static readonly Assembly Application = typeof(PoeHelper.Application.Pricing.PriceCatalog).Assembly;
    private static readonly Assembly Infrastructure = typeof(Poe2DbClient).Assembly;

    [Fact]
    public void DomainDependsOnNothingButTheBaseLibrary()
    {
        var references = Domain.GetReferencedAssemblies().Select(a => a.Name!).ToList();

        Assert.DoesNotContain(references, r => r.StartsWith("PoeHelper.", StringComparison.Ordinal));
        Assert.DoesNotContain(references, r => r is "System.Net.Http" or "Microsoft.Win32.Registry" || r.StartsWith("Microsoft.Windows", StringComparison.Ordinal));
    }

    [Fact]
    public void DomainTargetsPlainNet() =>
        Assert.DoesNotContain("windows", Domain.GetCustomAttribute<System.Runtime.Versioning.TargetFrameworkAttribute>()!.FrameworkName,
            StringComparison.OrdinalIgnoreCase);

    [Fact]
    public void InfrastructureDoesNotReferenceTheApp() =>
        Assert.DoesNotContain(Infrastructure.GetReferencedAssemblies(), a => a.Name == "PoeHelper");

    [Fact]
    public void ApplicationDependsOnlyOnTheDomain()
    {
        var references = Application.GetReferencedAssemblies().Select(a => a.Name!).ToList();

        Assert.Equal(["PoeHelper.Domain"], references.Where(r => r.StartsWith("PoeHelper.", StringComparison.Ordinal)));
        Assert.DoesNotContain(references, r => r is "System.Net.Http" or "Microsoft.Win32.Registry" || r.StartsWith("Microsoft.Windows", StringComparison.Ordinal));
        Assert.DoesNotContain("windows", Application.GetCustomAttribute<System.Runtime.Versioning.TargetFrameworkAttribute>()!.FrameworkName,
            StringComparison.OrdinalIgnoreCase);
    }
}
