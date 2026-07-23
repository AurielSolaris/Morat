#Requires -Version 5.1
<#
.SYNOPSIS
    Installs Morat system-wide: ensures the .NET runtime, copies to Program Files, adds it to PATH.

.DESCRIPTION
    1. Elevates to administrator (Program Files and the machine PATH both require it).
    2. Builds the app first if no published copy is found (calls build.ps1).
    3. Ensures the .NET runtime is installed (winget, falling back to the official
       dotnet-install script). Skip this with -SkipRuntime for a self-contained build.
    4. Copies the files to C:\Program Files\Morat and writes a `morat` command shim.
    5. Adds the install directory to the machine PATH.

.EXAMPLE
    .\install.ps1
#>
[CmdletBinding()]
param(
    [string]$InstallDir = (Join-Path $env:ProgramFiles 'Morat'),
    [string]$Source = (Join-Path $PSScriptRoot 'artifacts\publish'),
    [int]$RuntimeMajor = 10,
    [switch]$SkipRuntime
)

$ErrorActionPreference = 'Stop'

function Test-DotnetRuntime {
    param([int]$Major)
    $runtimes = & dotnet --list-runtimes 2>$null
    if (-not $runtimes) { return $false }
    return [bool]($runtimes | Select-String -SimpleMatch "Microsoft.NETCore.App $Major.")
}

function Add-ToMachinePath {
    param([string]$Dir)
    $current = [Environment]::GetEnvironmentVariable('Path', 'Machine')
    if (($current -split ';') -notcontains $Dir) {
        [Environment]::SetEnvironmentVariable('Path', ($current.TrimEnd(';') + ';' + $Dir), 'Machine')
        Write-Host "Added to PATH: $Dir"
    } else {
        Write-Host "Already on PATH: $Dir"
    }
    # Make it usable in this elevated session too; new terminals pick it up automatically.
    if (($env:Path -split ';') -notcontains $Dir) { $env:Path = "$env:Path;$Dir" }
}

# --- 1. Elevate. ---
$principal = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Write-Host "Elevation required - relaunching as administrator..." -ForegroundColor Yellow
    $runtimeArg = ''
    if ($SkipRuntime) { $runtimeArg = '-SkipRuntime' }
    $line = "-NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`" -InstallDir `"$InstallDir`" -Source `"$Source`" -RuntimeMajor $RuntimeMajor $runtimeArg"
    Start-Process -FilePath 'powershell.exe' -Verb RunAs -ArgumentList $line
    return
}

# --- 2. Build if there is nothing to install. ---
if (-not (Test-Path (Join-Path $Source 'morat.exe'))) {
    $build = Join-Path $PSScriptRoot 'build.ps1'
    if (-not (Test-Path $build)) {
        throw "No published build at '$Source', and build.ps1 is missing. Run build.ps1 first."
    }
    Write-Host "No build found - building first..." -ForegroundColor Cyan
    & $build -Output $Source
}

# --- 3. Ensure the .NET runtime. ---
if ($SkipRuntime) {
    Write-Host "Skipping runtime check (self-contained build)." -ForegroundColor DarkGray
} elseif (Test-DotnetRuntime -Major $RuntimeMajor) {
    Write-Host ".NET $RuntimeMajor runtime present." -ForegroundColor Green
} else {
    Write-Host "Installing the .NET $RuntimeMajor runtime..." -ForegroundColor Cyan
    if (Get-Command winget -ErrorAction SilentlyContinue) {
        & winget install --id "Microsoft.DotNet.Runtime.$RuntimeMajor" -e --source winget `
            --accept-package-agreements --accept-source-agreements
    }
    if (-not (Test-DotnetRuntime -Major $RuntimeMajor)) {
        Write-Host "winget unavailable or failed - using the official dotnet-install script..." -ForegroundColor Yellow
        $script = Join-Path $env:TEMP 'dotnet-install.ps1'
        Invoke-WebRequest -Uri 'https://dot.net/v1/dotnet-install.ps1' -OutFile $script -UseBasicParsing
        & $script -Runtime dotnet -Channel "$RuntimeMajor.0" -InstallDir (Join-Path $env:ProgramFiles 'dotnet')
        Add-ToMachinePath (Join-Path $env:ProgramFiles 'dotnet')
    }
}

# --- 4. Copy into Program Files. ---
Write-Host "Installing to $InstallDir ..." -ForegroundColor Cyan
if (Test-Path $InstallDir) {
    Get-ChildItem -Path $InstallDir -Force | Remove-Item -Recurse -Force -ErrorAction SilentlyContinue
} else {
    New-Item -ItemType Directory -Path $InstallDir -Force | Out-Null
}
Copy-Item -Path (Join-Path $Source '*') -Destination $InstallDir -Recurse -Force

# --- 5. PATH. ---
Add-ToMachinePath $InstallDir

Write-Host ""
Write-Host "Morat is installed." -ForegroundColor Green
Write-Host "Open a NEW terminal, then run:  morat setup"
Write-Host "Remember to set your provider's API-key environment variable (Morat never stores keys)."
