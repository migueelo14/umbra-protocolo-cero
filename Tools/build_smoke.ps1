param([string]$Exe, [string]$OutDir)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type @"
using System; using System.Runtime.InteropServices;
public static class W {
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] public static extern bool GetClientRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] public static extern bool ClientToScreen(IntPtr h, ref POINT p);
  [StructLayout(LayoutKind.Sequential)] public struct POINT { public int X, Y; }
  [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h);
  [DllImport("user32.dll")] public static extern bool SetCursorPos(int x, int y);
  [DllImport("user32.dll")] public static extern void keybd_event(byte vk, byte scan, uint flags, UIntPtr extra);
  [DllImport("user32.dll")] public static extern uint MapVirtualKey(uint code, uint type);
  [DllImport("user32.dll")] public static extern void mouse_event(uint f, int dx, int dy, uint d, UIntPtr e);
  [DllImport("user32.dll")] public static extern IntPtr GetForegroundWindow();
  [DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr h, int cmd);
  [DllImport("user32.dll")] public static extern bool BringWindowToTop(IntPtr h);
  [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint flags);
  [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
  public static bool Focus(IntPtr h) {
    if (GetForegroundWindow() == h) return true;
    for (int i = 0; i < 10; i++) {
      ShowWindow(h, 9); keybd_event(0x12, 0, 0, UIntPtr.Zero); keybd_event(0x12, 0, 2, UIntPtr.Zero);
      BringWindowToTop(h); SetForegroundWindow(h); System.Threading.Thread.Sleep(150);
      if (GetForegroundWindow() == h) return true;
    }
    return false;
  }
  public static void Key(byte vk, bool up) { keybd_event(vk, (byte)MapVirtualKey(vk,0), up ? 2u : 0u, UIntPtr.Zero); }
}
"@
function Client($h) { $r = New-Object W+RECT; [W]::GetClientRect($h, [ref]$r) | Out-Null; $p = New-Object W+POINT; [W]::ClientToScreen($h, [ref]$p) | Out-Null; return @($p.X, $p.Y, $r.R, $r.B) }
function Shot($h, $name) {
  # PrintWindow captura SOLO la ventana del juego (nunca otras ventanas del escritorio).
  $r = New-Object W+RECT; [W]::GetWindowRect($h, [ref]$r) | Out-Null
  $bmp = New-Object System.Drawing.Bitmap ($r.R - $r.L), ($r.B - $r.T)
  $g = [System.Drawing.Graphics]::FromImage($bmp); $hdc = $g.GetHdc(); [W]::PrintWindow($h, $hdc, 2) | Out-Null; $g.ReleaseHdc($hdc); $g.Dispose()
  $bmp.Save((Join-Path $OutDir $name), [System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
}
function Need($h) { if (-not [W]::Focus($h)) { throw "el juego no tiene el foco: prueba abortada" } }
Add-Type -AssemblyName System.Windows.Forms
function Aim($h, $fx, $fy) {
  Need $h; $c = Client $h
  $vs = [System.Windows.Forms.SystemInformation]::VirtualScreen
  $x = $c[0] + $c[2]*$fx; $y = $c[1] + $c[3]*$fy
  $nx = [int](($x - $vs.Left) * 65535 / ($vs.Width - 1)); $ny = [int](($y - $vs.Top) * 65535 / ($vs.Height - 1))
  # MOUSEEVENTF_MOVE | MOUSEEVENTF_ABSOLUTE | MOUSEEVENTF_VIRTUALDESK
  foreach ($i in 1..3) { [W]::mouse_event(0xC001, $nx, $ny, 0, [UIntPtr]::Zero); Start-Sleep -Milliseconds 60 }
}
function Hold($h, [byte[]]$vks, $ms) { Need $h; foreach ($k in $vks) { [W]::Key($k, $false) }; Start-Sleep -Milliseconds $ms; foreach ($k in $vks) { [W]::Key($k, $true) } }

[W]::SetProcessDPIAware() | Out-Null
$p = Start-Process -FilePath $Exe -ArgumentList '-screen-fullscreen','0','-screen-width','1280','-screen-height','720' -PassThru
try {
  $h = [IntPtr]::Zero
  for ($i = 0; $i -lt 60 -and $h -eq [IntPtr]::Zero; $i++) { Start-Sleep -Milliseconds 500; $p.Refresh(); $h = $p.MainWindowHandle }
  if ($h -eq [IntPtr]::Zero) { throw "sin ventana" }
  Start-Sleep -Seconds 10
  Need $h; Start-Sleep -Milliseconds 400
  Aim $h 0.5 0.5; Start-Sleep -Milliseconds 500
  Shot $h '01_inicio.png'
  Aim $h 0.85 0.5; Start-Sleep -Milliseconds 500
  Shot $h '02_apunta_derecha.png'
  Aim $h 0.5 0.15; Start-Sleep -Milliseconds 500
  Shot $h '03_apunta_arriba.png'
  Hold $h @(0x57) 1000; Start-Sleep -Milliseconds 700
  Shot $h '04_tras_W.png'
  Hold $h @(0x53) 2000; Start-Sleep -Milliseconds 700
  Shot $h '05_tras_S.png'
  Hold $h @(0x44) 1000; Start-Sleep -Milliseconds 700
  Shot $h '06_tras_D.png'
  Hold $h @(0x57, 0x44) 4000; Start-Sleep -Milliseconds 700
  Aim $h 0.2 0.8; Start-Sleep -Milliseconds 500
  Shot $h '07_tras_WD_apunta_abajo_izq.png'
  "alive=" + (-not $p.HasExited)
} finally {
  if (-not $p.HasExited) { $p.CloseMainWindow() | Out-Null; Start-Sleep -Seconds 2; if (-not $p.HasExited) { $p.Kill() } }
}
