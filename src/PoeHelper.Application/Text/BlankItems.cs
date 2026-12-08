namespace PoeHelper.Application.Text;

public static class BlankItems
{
    public static CraftItem For(ModPage page, int ilvl)
    {
        var name = page.Label.Text();
        var baseType = page.Group == ModPageGroup.Jewels ? PhraseText.Format(PhraseText.Template("SandboxJewelBase"), page.Id) : name;
        return CraftSim.BlankItem(page, ilvl, name, baseType);
    }
}
