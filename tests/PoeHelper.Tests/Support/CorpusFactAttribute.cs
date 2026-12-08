namespace PoeHelper.Tests.Support;

public sealed class CorpusFactAttribute : FactAttribute
{
    public CorpusFactAttribute()
    {
        if (!System.IO.Directory.Exists(Path.Combine(Directory, "poe2")))
            Skip = "Screenshot corpus not found: set POE_PRICE_CORPUS or put it into ./corpus";
    }

    public static string Directory =>
        Environment.GetEnvironmentVariable("POE_PRICE_CORPUS") is { Length: > 0 } path ? path : Path.Combine(RepositoryRoot(), "corpus");

    public static string RepositoryRoot()
    {
        var dir = new DirectoryInfo(AppContext.BaseDirectory);
        while (dir != null && !File.Exists(Path.Combine(dir.FullName, "PoeHelper.sln")))
            dir = dir.Parent;
        return dir?.FullName ?? AppContext.BaseDirectory;
    }
}
