#Requires -Version 5.1
<#
.SYNOPSIS
    Removes Morat: deletes the install directory and takes it off the machine PATH.
    The .NET runtime is left installed (other software may rely on it).
#>
[CmdletBinding()]
param(
    [string]$InstallDir = (Join-Path $env:ProgramFiles 'Morat')
)

$ErrorActionPreference = 'Stop'

$principal = New-Object Security.Principal.WindowsPrincipal([Security.Principal.WindowsIdentity]::GetCurrent())
if (-not $principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
    Write-Host "Elevation required - relaunching as administrator..." -ForegroundColor Yellow
    $line = "-NoProfile -ExecutionPolicy Bypass -File `"$PSCommandPath`" -InstallDir `"$InstallDir`""
    Start-Process -FilePath 'powershell.exe' -Verb RunAs -ArgumentList $line
    return
}

$current = [Environment]::GetEnvironmentVariable('Path', 'Machine')
$kept = ($current -split ';') | Where-Object { $_ -and $_ -ne $InstallDir }
[Environment]::SetEnvironmentVariable('Path', ($kept -join ';'), 'Machine')
Write-Host "Removed from PATH: $InstallDir"

if (Test-Path $InstallDir) {
    Remove-Item -Recurse -Force $InstallDir
    Write-Host "Deleted: $InstallDir"
} else {
    Write-Host "Nothing to delete at: $InstallDir"
}

Write-Host "Morat uninstalled. The .NET runtime was left in place." -ForegroundColor Green
