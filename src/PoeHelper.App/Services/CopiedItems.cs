namespace PoeHelper.App.Services;

public sealed record CopyContext(GameWindow Game, ScreenRect Anchor, Native.POINT Cursor, long EventTs);

public interface ICraftItemInbox
{
    // True when the item went to the craft tab.
    bool Offer(string itemText);
}

public interface IFarmItemCheck
{
    Task CheckAsync(string itemText, FarmItemKind kind, CopyContext copy);
}
