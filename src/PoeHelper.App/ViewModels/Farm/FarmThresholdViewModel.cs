using System.Windows.Media;

namespace PoeHelper.App.ViewModels.Farm;

public sealed partial class FarmThresholdViewModel(FarmRewardKind kind, string name, Action changed) : ObservableObject
{
    [ObservableProperty]
    private string _text = "";

    public FarmRewardKind Kind => kind;
    public string Hint { get; } = HintFor(kind);
    public string ToolTip => UiText.Format(Strings.Farm_ThresholdHint, name);
    public Brush Border => FarmUi.RewardColors(kind).Text;

    public bool Loading { get; set; }

    partial void OnTextChanged(string value)
    {
        if (!Loading)
            changed();
    }

    private static string HintFor(FarmRewardKind kind)
    {
        var label = kind == FarmRewardKind.Effectiveness ? Strings.Farm_Effectiveness : FarmUi.Reward(kind);
        return $"{char.ToUpperInvariant(label[0])}{label[1..]} ≥ %";
    }
}
