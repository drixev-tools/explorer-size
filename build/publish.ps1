<#
.SYNOPSIS
    Produces the portable, self-contained release of Explorer Size and packages it as a versioned zip.

.DESCRIPTION
    Publishes ExplorerSize.App unpackaged + self-contained (bundling the .NET and Windows App SDK
    runtimes) for the given runtime identifier(s), then zips each published folder into
    dist/ExplorerSize-<version>-<rid>.zip. The resulting zip is xcopy-deployable: extract and run
    ExplorerSize.exe on any supported Windows machine with no installer and no prerequisites.

.PARAMETER Configuration
    Build configuration (default: Release).

.PARAMETER Runtimes
    One or more runtime identifiers to publish (default: win-x64). Example: -Runtimes win-x64,win-arm64

.EXAMPLE
    ./build/publish.ps1
    ./build/publish.ps1 -Runtimes win-x64,win-arm64
#>
[CmdletBinding()]
param(
    [string]$Configuration = 'Release',
    [string[]]$Runtimes = @('win-x64')
)

$ErrorActionPreference = 'Stop'

$repoRoot = Split-Path -Parent $PSScriptRoot
$project = Join-Path $repoRoot 'src/ExplorerSize.App/ExplorerSize.App.csproj'
$distDir = Join-Path $repoRoot 'dist'

[xml]$csproj = Get-Content $project
$version = ($csproj.Project.PropertyGroup.Version | Where-Object { $_ } | Select-Object -First 1)
if (-not $version) { $version = '0.0.0' }

New-Item -ItemType Directory -Force -Path $distDir | Out-Null

foreach ($rid in $Runtimes) {
    Write-Host "Publishing $rid (v$version, $Configuration)..." -ForegroundColor Cyan

    $publishDir = Join-Path $repoRoot "src/ExplorerSize.App/bin/$Configuration/net9.0-windows10.0.19041.0/$rid/publish"

    dotnet publish $project `
        -c $Configuration `
        -r $rid `
        --self-contained true `
        -p:WindowsPackageType=None `
        -p:WindowsAppSDKSelfContained=true

    if ($LASTEXITCODE -ne 0) { throw "Publish failed for $rid" }

    $zipPath = Join-Path $distDir "ExplorerSize-$version-$rid.zip"
    if (Test-Path $zipPath) { Remove-Item $zipPath -Force }

    Write-Host "Zipping -> $zipPath" -ForegroundColor Cyan
    Compress-Archive -Path (Join-Path $publishDir '*') -DestinationPath $zipPath

    Write-Host "Created $zipPath" -ForegroundColor Green
}

Write-Host "Done. Portable artifacts are in $distDir" -ForegroundColor Green
