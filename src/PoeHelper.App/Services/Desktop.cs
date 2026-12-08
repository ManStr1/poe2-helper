using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;

namespace PoeHelper.App.Services;

public interface IDesktop
{
    bool Confirm(string question);

    // False when the clipboard stayed busy.
    bool CopyText(string text);

    string? PastedText();

    void OpenUrl(string url);
}

public sealed class Desktop : IDesktop
{
    public bool Confirm(string question) =>
        MessageBox.Show(System.Windows.Application.Current.MainWindow!, question, "PoE Helper", MessageBoxButton.YesNo,
            MessageBoxImage.Question) == MessageBoxResult.Yes;

    public bool CopyText(string text)
    {
        for (var attempt = 0; attempt < 10; attempt++)
        {
            try
            {
                Clipboard.SetDataObject(text, copy: true);
                return true;
            }
            catch (COMException)
            {
                Thread.Sleep(10);
            }
        }
        return false;
    }

    public string? PastedText() => ClipboardText.Read();

    public void OpenUrl(string url) => Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
}
