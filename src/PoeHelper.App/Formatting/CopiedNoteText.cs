namespace PoeHelper.App.Formatting;

internal static class CopiedNoteText
{
    public static string Format(CopiedWithoutPrice c) => c.Note switch
    {
        CopiedNote.InCraft => UiText.Format(Strings.Copied_InCraft, c.Name),
        CopiedNote.InCraftNeedsAdvancedCopy => UiText.Format(Strings.Copied_InCraftNeedsAdvancedCopy, c.Name),
        CopiedNote.PricesLoading => UiText.Format(Strings.Copied_PricesLoading, c.Name),
        _ => UiText.Format(Strings.Copied_NotPriced, c.Name),
    };
}
