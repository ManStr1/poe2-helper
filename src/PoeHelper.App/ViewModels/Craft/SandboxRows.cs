using System.Windows;
using System.Windows.Media;

namespace PoeHelper.App.ViewModels.Craft;

public sealed record SandboxLogRow(string Number, string Label, string Summary, IReadOnlyList<TextPart> Cost, IReadOnlyList<ImageSource> Icons,
    IReadOnlyList<SandboxChange> Changes)
{
    public Visibility SummaryVisibility => Changes.Count == 0 && Summary.Length > 0 ? Visibility.Visible : Visibility.Collapsed;
}

public sealed record SandboxChange(string Sign, string Text, Brush Brush);

public sealed record SandboxRevealRow(int Index, string Text, string Detail, AffixMod Mod);
