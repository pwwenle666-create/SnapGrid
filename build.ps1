$ErrorActionPreference = 'Stop'
$csc = 'C:\Windows\Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path $csc)) {
    throw "csc.exe not found at $csc"
}

$dir = Split-Path -Parent $MyInvocation.MyCommand.Path
$out = Join-Path $dir 'SnapGrid.exe'
$ico = Join-Path $dir 'app.ico'
$sources = @(
    (Join-Path $dir 'Win32.cs'),
    (Join-Path $dir 'Config.cs'),
    (Join-Path $dir 'WindowManager.cs'),
    (Join-Path $dir 'OverlayForm.cs'),
    (Join-Path $dir 'SettingsForm.cs'),
    (Join-Path $dir 'TrayAppContext.cs'),
    (Join-Path $dir 'Program.cs')
)

$argsList = @(
    '/nologo',
    '/target:winexe',
    '/optimize+',
    '/platform:anycpu',
    "/out:$out"
)
if (Test-Path $ico) {
    $argsList += "/win32icon:$ico"
}
$argsList += @(
    '/r:System.dll',
    '/r:System.Core.dll',
    '/r:System.Drawing.dll',
    '/r:System.Windows.Forms.dll',
    '/r:System.Web.Extensions.dll'
)
$argsList += $sources

& $csc @argsList
if ($LASTEXITCODE -ne 0) {
    throw "Compilation failed with exit code $LASTEXITCODE"
}
Write-Output "Built successfully: $out"
$size = (Get-Item $out).Length
Write-Output "Executable size: $size bytes"
