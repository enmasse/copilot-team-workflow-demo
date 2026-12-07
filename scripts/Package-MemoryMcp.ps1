#Requires -Version 7.4

<#
.SYNOPSIS
Creates a self-contained, RID-specific Masse Memory MCP plugin archive.

.PARAMETER Runtime
.NET runtime identifier to publish.

.PARAMETER Version
Version written into the archive name and staged plugin manifest.

.PARAMETER OutputRoot
Directory that receives the archive and SHA256SUMS.txt.
#>
[CmdletBinding()]
param(
    [ValidateSet('win-x64', 'win-arm64', 'osx-arm64', 'linux-x64', 'linux-arm64')]
    [Parameter(Mandatory)]
    [string] $Runtime,

    [ValidatePattern('^\d+\.\d+\.\d+(?:-[0-9A-Za-z.-]+)?$')]
    [string] $Version,

    [string] $OutputRoot = (Join-Path $PSScriptRoot '..\dist')
)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest
Add-Type -AssemblyName System.IO.Compression
Add-Type -AssemblyName System.IO.Compression.FileSystem

$repositoryRoot = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '..'))
$pluginRoot = Join-Path $repositoryRoot 'plugins\masse-memory-mcp'
$manifestPath = Join-Path $pluginRoot 'plugin.json'
$manifest = Get-Content -LiteralPath $manifestPath -Raw | ConvertFrom-Json
if (-not $Version)
{
    $Version = [string]$manifest.version
}
if ($Version -ne $manifest.version)
{
    throw "Package version $Version does not match plugin manifest version $($manifest.version)."
}

$outputRootPath = [IO.Path]::GetFullPath($OutputRoot)
$stage = Join-Path $outputRootPath ".masse-memory-mcp-$Runtime-$([Guid]::NewGuid().ToString('N'))"
$publish = Join-Path $stage 'bin'
$archive = Join-Path $outputRootPath "masse-memory-mcp-$Version-$Runtime.zip"
$binaryName = 'masse-memory' + $(if ($Runtime.StartsWith('win-')) { '.exe' } else { '' })

function New-PluginArchive
{
    param(
        [Parameter(Mandatory)]
        [string] $Root,

        [Parameter(Mandatory)]
        [string[]] $Executables,

        [Parameter(Mandatory)]
        [string] $Destination
    )

    $executableSet = [Collections.Generic.HashSet[string]]::new([StringComparer]::OrdinalIgnoreCase)
    foreach ($executable in $Executables)
    {
        $executableSet.Add([IO.Path]::GetFullPath($executable)) | Out-Null
    }

    $zip = [IO.Compression.ZipFile]::Open(
        $Destination,
        [IO.Compression.ZipArchiveMode]::Create)
    try
    {
        foreach ($file in Get-ChildItem -LiteralPath $Root -File -Recurse)
        {
            $relative = [IO.Path]::GetRelativePath($Root, $file.FullName).Replace('\', '/')
            $entry = $zip.CreateEntry($relative)
            $entry.LastWriteTime = [DateTimeOffset]::new(1980, 1, 1, 0, 0, 0, [TimeSpan]::Zero)
            $entry.ExternalAttributes = if ($executableSet.Contains([IO.Path]::GetFullPath($file.FullName)))
            {
                0x81ED -shl 16
            }
            else
            {
                0x81A4 -shl 16
            }
            $input = [IO.File]::OpenRead($file.FullName)
            $output = $entry.Open()
            try
            {
                $input.CopyTo($output)
            }
            finally
            {
                $output.Dispose()
                $input.Dispose()
            }
        }
    }
    finally
    {
        $zip.Dispose()
    }
}

New-Item -ItemType Directory -Path $outputRootPath -Force | Out-Null
try
{
    New-Item -ItemType Directory -Path $stage -Force | Out-Null
    New-Item -ItemType Directory -Path $publish -Force | Out-Null
    Copy-Item -LiteralPath (Join-Path $pluginRoot 'README.md') -Destination $stage
    Copy-Item -LiteralPath (Join-Path $pluginRoot 'plugin.json') -Destination $stage
    Copy-Item -LiteralPath (Join-Path $pluginRoot 'skills') -Destination $stage -Recurse

    & dotnet publish (Join-Path $pluginRoot 'server\memory.cs') `
        --configuration Release `
        --runtime $Runtime `
        --self-contained true `
        --output $publish `
        --nologo `
        -p:Version=$Version `
        -p:RuntimeIdentifier=$Runtime `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=true `
        -p:DebugSymbols=false `
        -p:DebugType=None
    if ($LASTEXITCODE -ne 0)
    {
        throw "Publishing masse-memory-mcp for $Runtime failed with exit code $LASTEXITCODE."
    }

    $publishedExecutable = Join-Path $publish ('memory' + $(if ($Runtime.StartsWith('win-')) { '.exe' } else { '' }))
    if (-not (Test-Path -LiteralPath $publishedExecutable -PathType Leaf))
    {
        throw "Publishing masse-memory-mcp did not produce $(Split-Path -Leaf $publishedExecutable)."
    }
    $executable = Join-Path $publish $binaryName
    Move-Item -LiteralPath $publishedExecutable -Destination $executable -Force
    Get-ChildItem -LiteralPath $publish -Filter '*.lib' -File -ErrorAction SilentlyContinue |
        Remove-Item -Force

    $packagedManifest = Get-Content -LiteralPath (Join-Path $stage 'plugin.json') -Raw | ConvertFrom-Json
    $packagedManifest.version = $Version
    $packagedManifest | ConvertTo-Json -Depth 20 |
        Set-Content -LiteralPath (Join-Path $stage 'plugin.json') -Encoding utf8NoBOM

    $mcp = @{
        '$schema' = 'https://agent-plugins.org/schemas/1.0.0/mcp.schema.json'
        mcpServers = @{
            memory = @{
                type = 'stdio'
                command = "./bin/$binaryName"
                cwd = '${PLUGIN_ROOT}'
                env = @{
                    COPILOT_MEMORY_HOME = '${PLUGIN_DATA}'
                }
            }
        }
    }
    $mcp | ConvertTo-Json -Depth 20 |
        Set-Content -LiteralPath (Join-Path $stage 'mcp.json') -Encoding utf8NoBOM

    $executables = @($executable)
    $foundryHost = Join-Path $publish 'foundry-local-host'
    if (Test-Path -LiteralPath $foundryHost -PathType Leaf)
    {
        $executables += $foundryHost
    }
    if ($Runtime.StartsWith('osx-'))
    {
        $codesign = Get-Command codesign -ErrorAction SilentlyContinue
        if (-not $codesign)
        {
            throw 'codesign is required to package a macOS RID.'
        }
        foreach ($item in $executables)
        {
            & $codesign.Source --force --sign - $item
            if ($LASTEXITCODE -ne 0)
            {
                throw "Ad-hoc signing failed for $(Split-Path -Leaf $item)."
            }
        }
    }

    if (Test-Path -LiteralPath $archive)
    {
        Remove-Item -LiteralPath $archive -Force
    }
    New-PluginArchive -Root $stage -Executables $executables -Destination $archive

    $hash = (Get-FileHash -LiteralPath $archive -Algorithm SHA256).Hash.ToLowerInvariant()
    "$hash  $(Split-Path -Leaf $archive)" |
        Set-Content -LiteralPath (Join-Path $outputRootPath 'SHA256SUMS.txt') -Encoding ascii
    Write-Output "Packaged $(Split-Path -Leaf $archive)"
}
finally
{
    if (Test-Path -LiteralPath $stage)
    {
        Remove-Item -LiteralPath $stage -Recurse -Force
    }
}
