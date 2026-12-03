# Prueba de humo PASIVA de la build: abre el juego en ventana y captura SOLO su ventana (PrintWindow)
# en varios instantes. No envía teclado ni ratón: no interfiere con el uso del PC.
param([string]$Exe, [string]$OutDir, [int[]]$At = @(6, 14, 40), [string[]]$Extra = @())
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Drawing
Add-Type @"
using System; using System.Runtime.InteropServices;
public static class PW {
  [StructLayout(LayoutKind.Sequential)] public struct RECT { public int L, T, R, B; }
  [DllImport("user32.dll")] public static extern bool GetWindowRect(IntPtr h, out RECT r);
  [DllImport("user32.dll")] public static extern bool PrintWindow(IntPtr h, IntPtr hdc, uint flags);
  [DllImport("user32.dll")] public static extern bool SetProcessDPIAware();
}
"@
[PW]::SetProcessDPIAware() | Out-Null
New-Item -ItemType Directory -Force $OutDir | Out-Null
$p = Start-Process -FilePath $Exe -ArgumentList (@('-screen-fullscreen','0','-screen-width','1280','-screen-height','720') + $Extra) -PassThru
$t0 = Get-Date
try {
  $h = [IntPtr]::Zero
  for ($i = 0; $i -lt 60 -and $h -eq [IntPtr]::Zero; $i++) { Start-Sleep -Milliseconds 500; $p.Refresh(); $h = $p.MainWindowHandle }
  if ($h -eq [IntPtr]::Zero) { throw "sin ventana" }
  foreach ($s in $At) {
    $wait = $s - ((Get-Date) - $t0).TotalSeconds; if ($wait -gt 0) { Start-Sleep -Milliseconds ([int]($wait * 1000)) }
    if ($p.HasExited) { throw "el juego se cerró antes de t=$s s" }
    $r = New-Object PW+RECT; [PW]::GetWindowRect($h, [ref]$r) | Out-Null
    $bmp = New-Object System.Drawing.Bitmap ($r.R - $r.L), ($r.B - $r.T)
    $g = [System.Drawing.Graphics]::FromImage($bmp); $hdc = $g.GetHdc(); [PW]::PrintWindow($h, $hdc, 2) | Out-Null; $g.ReleaseHdc($hdc); $g.Dispose()
    $bmp.Save((Join-Path $OutDir ("t{0:00}s.png" -f $s)), [System.Drawing.Imaging.ImageFormat]::Png); $bmp.Dispose()
  }
  "alive=" + (-not $p.HasExited)
} finally {
  if (-not $p.HasExited) { $p.CloseMainWindow() | Out-Null; Start-Sleep -Seconds 2; if (-not $p.HasExited) { $p.Kill() } }
}
