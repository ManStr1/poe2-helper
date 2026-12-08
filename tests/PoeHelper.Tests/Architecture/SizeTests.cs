using PoeHelper.Tests.Support;

namespace PoeHelper.Tests.Architecture;

public class SizeTests
{
    private const int MaxLines = 300;

    public static TheoryData<string> Projects => new() { "src/PoeHelper.Domain", "src/PoeHelper.Application", "src/PoeHelper.Infrastructure", "src/PoeHelper.App", "tools/PoeHelper.Collector" };

    [Theory]
    [MemberData(nameof(Projects))]
    public void SourceFilesStayWithinTheLimit(string project)
    {
        var root = Path.Combine(CorpusFactAttribute.RepositoryRoot(), project);
        var tooLong = Directory.EnumerateFiles(root, "*.cs", SearchOption.AllDirectories)
            .Where(f => !f.Contains($"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}", StringComparison.Ordinal))
            .Where(f => !f.EndsWith(".Designer.cs", StringComparison.Ordinal))
            .Select(f => (File: Path.GetRelativePath(root, f), Lines: File.ReadLines(f).Count()))
            .Where(x => x.Lines > MaxLines)
            .Select(x => $"{x.File}: {x.Lines}")
            .ToList();

        Assert.Empty(tooLong);
    }
}
