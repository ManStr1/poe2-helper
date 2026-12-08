param([int]$ProcId, [string]$OutDir = "spike-out/ui")
Add-Type -AssemblyName UIAutomationClient, UIAutomationTypes
Add-Type -ReferencedAssemblies System.Drawing @"
using System; using System.Runtime.InteropServices; using System.Drawing;
public static class PW {
 [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
 [DllImport("user32.dll")] static extern bool PrintWindow(IntPtr h, IntPtr dc, uint flags);
 [DllImport("user32.dll")] static extern bool GetWindowRect(IntPtr h, out RECT r);
 public struct RECT { public int L, T, R, B; }
 public static void Shot(IntPtr h, string path) {
  RECT r; GetWindowRect(h, out r);
  using (var b = new Bitmap(r.R - r.L, r.B - r.T)) { using (var g = Graphics.FromImage(b)) { var dc = g.GetHdc(); PrintWindow(h, dc, 2); g.ReleaseHdc(dc); } b.Save(path); } }
}
"@
[PW]::SetProcessDPIAware() | Out-Null
$A = [System.Windows.Automation.AutomationElement]
$h = (Get-Process -Id $ProcId).MainWindowHandle
$root = $A::FromHandle($h)
$tabs = $root.FindAll([System.Windows.Automation.TreeScope]::Descendants, (New-Object System.Windows.Automation.PropertyCondition($A::ControlTypeProperty, [System.Windows.Automation.ControlType]::TabItem)))
$dir = (New-Item -ItemType Directory -Force $OutDir).FullName
$i = 0
foreach ($t in $tabs) { $t.GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select(); Start-Sleep -Milliseconds 600; [PW]::Shot($h, "$dir\tab$i.png"); $i++ }
$tabs[0].GetCurrentPattern([System.Windows.Automation.SelectionItemPattern]::Pattern).Select()
"tabs $i"
