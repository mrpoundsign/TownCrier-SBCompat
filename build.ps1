param(
    [switch]$SkipTests,
    [switch]$SelfContained
)

$ErrorActionPreference = 'Stop'
$root = Split-Path -Parent $MyInvocation.MyCommand.Path
Push-Location $root
try {
    if (-not $SkipTests) {
        Write-Host '==> Running .NET 8 unit & integration tests...' -ForegroundColor Cyan
        dotnet test --configuration Release
        if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
    }

    $outDir = Join-Path $root 'dist\win-x64'
    Write-Host "==> Publishing TownCrier.SBCompat to $outDir ..." -ForegroundColor Cyan
    $scArg = if ($SelfContained) { '--self-contained' } else { '--no-self-contained' }
    dotnet publish src\TownCrier.SBCompat\TownCrier.SBCompat.csproj `
        -c Release `
        -r win-x64 `
        $scArg `
        -o $outDir
    if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }

    Copy-Item -Path (Join-Path $root 'plugin.json') -Destination (Join-Path $outDir 'plugin.json') -Force
    Write-Host "✓ Published plugin package to $outDir" -ForegroundColor Green
} finally {
    Pop-Location
}
