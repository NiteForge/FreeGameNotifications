param([string]$Configuration = 'Release')
$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot

Write-Host "==> Building FreeGameNotificationsNG ($Configuration)..." -ForegroundColor Cyan
dotnet build (Join-Path $root 'source\FreeGameNotifications.csproj') -c $Configuration -m:4 -p:DebugType=none -p:DebugSymbols=false
if ($LASTEXITCODE -ne 0) { throw "Build failed." }

$outDir = Join-Path $root "source\bin\$Configuration\net462"
$toolbox = "$env:LOCALAPPDATA\Playnite\Toolbox.exe"
if (Test-Path $toolbox) {
    Write-Host "==> Packaging extension (.pext)..." -ForegroundColor Cyan
    Get-ChildItem -Path $root -Filter "*.pext" | Remove-Item -Force
    & $toolbox pack $outDir $root
    if ($LASTEXITCODE -ne 0) { throw "Packaging failed." }
} else {
    Write-Host "Toolbox.exe not found at $toolbox; skipping .pext packaging." -ForegroundColor Yellow
}
