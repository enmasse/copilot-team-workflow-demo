<#
.SYNOPSIS
Starts the memory MCP server with a .NET 11 SDK.
.DESCRIPTION
Selects the first dotnet executable that reports an 11.x SDK, checking DOTNET_ROOT, the per-user
install under the user profile, and PATH. Build output goes to stderr so stdout carries only MCP traffic.
Exits with an error when no .NET 11 SDK is found.
.PARAMETER ResolveOnly
Prints the selected dotnet path and exits without building or starting the server.
.EXAMPLE
./start.ps1 -ResolveOnly
#>
param([switch]$ResolveOnly)

$ErrorActionPreference = 'Stop'
$candidates = @()
if ($env:DOTNET_ROOT) { $candidates += Join-Path $env:DOTNET_ROOT 'dotnet.exe' }
$candidates += Join-Path $env:USERPROFILE '.dotnet\dotnet.exe'
$candidates += @(Get-Command dotnet -All -ErrorAction SilentlyContinue | ForEach-Object Source)

$dotnet = $candidates | Where-Object { $_ -and (Test-Path -LiteralPath $_) } | Where-Object {
    (& $_ --version 2>$null) -like '11.*'
} | Select-Object -First 1

if (-not $dotnet) {
    [Console]::Error.WriteLine('The memory MCP server requires a .NET 11 SDK, which was not found.')
    exit 1
}
if ($ResolveOnly) { $dotnet; return }

$source = Join-Path $PSScriptRoot 'memory.cs'
& $dotnet build $source --nologo -v q 2>&1 | ForEach-Object { [Console]::Error.WriteLine($_) }
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
& $dotnet run --file $source --no-build
exit $LASTEXITCODE
