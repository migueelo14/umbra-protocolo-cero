<#
.SYNOPSIS
  Prepara los archivos de la entrega 005_PMYDM con el nombre exacto que pide la tarea.

.EXAMPLE
  powershell -ExecutionPolicy Bypass -File Tools\preparar_entrega.ps1 -Apellido1 Perez -Apellido2 Lopez -Nombre Ana -Video "C:\ruta\grabacion.mp4"

  Crea en Entrega\:
    005_PMYDM_Perez_Lopez_Ana.apk   (copia de Builds\Android\UMBRA_ProtocoloCero.apk)
    005_PMYDM_Perez_Lopez_Ana.mp4   (si se pasa -Video; comprueba que dura 6:00 como máximo)
  Quita tildes, ñ y espacios de los nombres.
#>
param(
    [Parameter(Mandatory = $true)][string]$Apellido1,
    [Parameter(Mandatory = $true)][string]$Apellido2,
    [Parameter(Mandatory = $true)][string]$Nombre,
    [string]$Video = ""
)

$ErrorActionPreference = "Stop"
$root = Split-Path -Parent $PSScriptRoot

function Format-Part([string]$s) {
    $s = $s.Replace("ñ", "n").Replace("Ñ", "N")
    $d = $s.Normalize([Text.NormalizationForm]::FormD)
    $sb = New-Object Text.StringBuilder
    foreach ($c in $d.ToCharArray()) {
        if ([Globalization.CharUnicodeInfo]::GetUnicodeCategory($c) -ne [Globalization.UnicodeCategory]::NonSpacingMark) { [void]$sb.Append($c) }
    }
    return ($sb.ToString() -replace '[^A-Za-z0-9]', '')
}

$base = "005_PMYDM_{0}_{1}_{2}" -f (Format-Part $Apellido1), (Format-Part $Apellido2), (Format-Part $Nombre)
$out = Join-Path $root "Entrega"
New-Item -ItemType Directory -Force $out | Out-Null

$apk = Join-Path $root "Builds\Android\UMBRA_ProtocoloCero.apk"
if (-not (Test-Path $apk)) { throw "No existe $apk. Compila el APK con UMBRA > Build > Android APK." }
Copy-Item $apk (Join-Path $out "$base.apk") -Force
Write-Output "APK   -> Entrega\$base.apk"

if ($Video) {
    if (-not (Test-Path $Video)) { throw "No existe el vídeo $Video" }
    $shell = New-Object -ComObject Shell.Application
    $folder = $shell.Namespace((Split-Path -Parent (Resolve-Path $Video)))
    $item = $folder.ParseName((Split-Path -Leaf $Video))
    $ticks = $item.ExtendedProperty("System.Media.Duration")
    if ($ticks) {
        $secs = [math]::Round($ticks / 1e7)
        $txt = "{0}:{1:00}" -f [math]::Floor($secs / 60), ($secs % 60)
        if ($secs -gt 360) { Write-Warning "El vídeo dura $txt y el máximo es 6:00. Recórtalo antes de entregarlo." }
        else { Write-Output "Vídeo dura $txt (máximo 6:00): OK" }
    } else { Write-Warning "No se pudo leer la duración del vídeo. Compruébala a mano (máximo 6:00)." }
    if ([IO.Path]::GetExtension($Video).ToLower() -ne ".mp4") { Write-Warning "El vídeo debe ser MP4." }
    Copy-Item $Video (Join-Path $out "$base.mp4") -Force
    Write-Output "Vídeo -> Entrega\$base.mp4"
}
