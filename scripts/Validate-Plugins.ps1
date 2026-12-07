#Requires -Version 7.4

<#
.SYNOPSIS
Validates versioned Agent Plugin source and marketplace metadata.

.PARAMETER Plugin
Plugin to validate, or All for both release-managed plugins.

.PARAMETER ExpectedVersion
Version that the selected plugin manifest and marketplace entry must match.
#>
[CmdletBinding()]
param(
    [ValidateSet('masse-engineering-toolkit', 'masse-memory-mcp', 'All')]
    [string] $Plugin = 'All',

    [ValidatePattern('^\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?$')]
    [string] $ExpectedVersion
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

$repositoryRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$marketplacePath = Join-Path $repositoryRoot '.github\plugin\marketplace.json'
$marketplace = Get-Content -LiteralPath $marketplacePath -Raw | ConvertFrom-Json
$pluginNames = if ($Plugin -eq 'All')
{
    @('masse-engineering-toolkit', 'masse-memory-mcp')
}
else
{
    @($Plugin)
}

if ([string]::IsNullOrWhiteSpace($marketplace.name))
{
    throw 'Marketplace must have a name.'
}

foreach ($pluginName in $pluginNames)
{
    $entries = @($marketplace.plugins | Where-Object name -eq $pluginName)
    if ($entries.Count -ne 1)
    {
        throw "Marketplace must contain exactly one $pluginName entry."
    }

    $entry = $entries[0]
    $expectedSource = "./plugins/$pluginName"
    if ($entry.source -ne $expectedSource)
    {
        throw "Marketplace source for $pluginName must be $expectedSource."
    }

    $pluginRoot = [IO.Path]::GetFullPath((Join-Path $repositoryRoot $expectedSource))
    $manifestPath = Join-Path $pluginRoot 'plugin.json'
    if (-not (Test-Path -LiteralPath $manifestPath -PathType Leaf))
    {
        throw "Missing plugin manifest: $pluginName."
    }

    $manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
    if ($manifest.'$schema' -ne 'https://agent-plugins.org/schemas/1.0.0/plugin.schema.json')
    {
        throw "Invalid Agent Plugin schema for $pluginName."
    }
    if ($manifest.name -ne $pluginName -or $entry.name -ne $pluginName)
    {
        throw "Plugin name and marketplace entry disagree for $pluginName."
    }
    if ($manifest.version -notmatch '^\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?$')
    {
        throw "Invalid semantic version for $pluginName."
    }
    if ($manifest.version -ne $entry.version)
    {
        throw "Plugin manifest and marketplace versions disagree for $pluginName."
    }
    if ($ExpectedVersion -and $manifest.version -ne $ExpectedVersion)
    {
        throw "Expected version $ExpectedVersion for $pluginName, but found $($manifest.version)."
    }
    if (-not (Test-Path -LiteralPath (Join-Path $pluginRoot 'README.md') -PathType Leaf))
    {
        throw "$pluginName must have a README.md."
    }

    $skills = @(Get-ChildItem -LiteralPath (Join-Path $pluginRoot 'skills') -Directory -ErrorAction SilentlyContinue)
    foreach ($skill in $skills)
    {
        $skillPath = Join-Path $skill.FullName 'SKILL.md'
        if (-not (Test-Path -LiteralPath $skillPath -PathType Leaf))
        {
            throw "$pluginName skill $($skill.Name) is missing SKILL.md."
        }
        $content = Get-Content -LiteralPath $skillPath -Raw
        if ($content -notmatch "(?m)^name:\s*$([Regex]::Escape($skill.Name))\s*$")
        {
            throw "$pluginName skill $($skill.Name) has a mismatched frontmatter name."
        }
    }
}

$toolkitRoot = Join-Path $repositoryRoot 'plugins\masse-engineering-toolkit'
if ($pluginNames -contains 'masse-engineering-toolkit' -and
    (Test-Path -LiteralPath (Join-Path $toolkitRoot 'mcp.json')))
{
    throw 'masse-engineering-toolkit must not contain an MCP server for its version-only release flow.'
}

$memoryRoot = Join-Path $repositoryRoot 'plugins\masse-memory-mcp'
if ($pluginNames -contains 'masse-memory-mcp')
{
    $mcpPath = Join-Path $memoryRoot 'mcp.json'
    if (-not (Test-Path -LiteralPath $mcpPath -PathType Leaf))
    {
        throw 'masse-memory-mcp is missing its development mcp.json.'
    }
    $mcp = Get-Content -LiteralPath $mcpPath -Raw | ConvertFrom-Json
    $server = $mcp.mcpServers.memory
    if (-not $server -or $server.type -ne 'stdio' -or $server.env.COPILOT_MEMORY_HOME -ne '${PLUGIN_DATA}')
    {
        throw 'masse-memory-mcp development configuration must be stdio and store data in ${PLUGIN_DATA}.'
    }
    if ($server.command -ne 'powershell' -or $server.args -notcontains '${PLUGIN_ROOT}/server/start.ps1')
    {
        throw 'masse-memory-mcp source configuration must use the PowerShell launcher.'
    }
}

Write-Output "Validated $($pluginNames -join ', ')."
