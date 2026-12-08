namespace PoeHelper.App.ViewModels.Farm;

public sealed partial class FarmStatus : ObservableObject
{
    [ObservableProperty]
    private string _text =
        UiText.Format(Strings.Farm_Intro, Strings.Poe2Db_FarmSource);
}
