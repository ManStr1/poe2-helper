using System.Runtime.InteropServices;
using System.Windows;

namespace PoeHelper.App.Services;

public static class ClipboardText
{
    // The game may still hold the clipboard: a few short retries.
    public static string? Read()
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            try
            {
                return Clipboard.ContainsText() ? Clipboard.GetText() : null;
            }
            catch (COMException)
            {
                Thread.Sleep(5);
            }
        }
        return null;
    }
}
