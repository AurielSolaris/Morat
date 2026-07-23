#Requires -Version 5.1
<#
.SYNOPSIS
    Builds and publishes Morat into a distributable folder.

.DESCRIPTION
    Runs the test suite (unless -SkipTests) and then publishes Cherub.Cli in Release.
    Framework-dependent by default — the result needs the .NET runtime, which install.ps1
    ensures is present. Pass -SelfContained for a standalone single-file build that bundles
    the runtime and needs nothing installed.

.EXAMPLE
    .\build.ps1
    Test, then publish a framework-dependent build to .\artifacts\publish.

.EXAMPLE
    .\build.ps1 -SelfContained
    Publish a single self-contained cherub.exe with the runtime bundled in.
#>
[CmdletBinding()]
param(
    [string]$Configuration = 'Release',
    [string]$Output = (Join-Path $PSScriptRoot 'artifacts\publish'),
    [string]$Runtime = 'win-x64',
    [switch]$SelfContained,
    [switch]$SkipTests
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$solution = Join-Path $root 'Cherub.slnx'
$project = Join-Path $root 'src\Cherub.Cli\Cherub.Cli.csproj'

if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
    throw "The .NET SDK is required to build. Get it from https://dot.net. (To install just the runtime for an already-built copy, use install.ps1.)"
}

if (-not $SkipTests) {
    Write-Host "Running tests..." -ForegroundColor Cyan
    & dotnet test $solution -c $Configuration --nologo
    if ($LASTEXITCODE -ne 0) {
        throw "Tests failed - not publishing. Every change ships green (see CONTRIBUTING.md)."
    }
}

Write-Host "Publishing $Configuration to $Output ..." -ForegroundColor Cyan
if (Test-Path $Output) { Remove-Item -Recurse -Force $Output }

$publishArgs = @('publish', $project, '-c', $Configuration, '-o', $Output, '--nologo')
if ($SelfContained) {
    $publishArgs += @('-r', $Runtime, '--self-contained', 'true',
        '-p:PublishSingleFile=true', '-p:IncludeNativeLibrariesForSelfExtract=true')
} else {
    $publishArgs += @('--self-contained', 'false')
}

& dotnet @publishArgs
if ($LASTEXITCODE -ne 0) { throw "dotnet publish failed." }

Write-Host ""
Write-Host "Published Morat to:" -ForegroundColor Green
Write-Host "  $Output"
Write-Host "Install it system-wide with:  .\install.ps1"
