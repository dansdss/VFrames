#Requires -Version 5.1
# SPDX-License-Identifier: GPL-3.0-only
# Copyright (C) 2026 dansdss
<#
.SYNOPSIS
    Builds VFrames.exe (GUI) and VFrames-cli.exe (CLI) as a portable release folder.

.DESCRIPTION
    Publishes self-contained single-file Windows x64 executables, copies the runtime
    resources (languages, FFmpeg, licenses and README) into publish\VFrames, and creates
    dist\VFrames-<version>-win-x64.zip for a GitHub Release unless -NoArchive is used.
    All generated files stay inside the repository folder and are ignored by Git.

.PARAMETER FfmpegPath
    Optional path to ffmpeg.exe. When omitted, ffmpeg is located through PATH.

.PARAMETER NoArchive
    Builds publish\VFrames only and skips the ZIP archive in dist\.
#>
[CmdletBinding()]
param(
    [string]$FfmpegPath,
    [switch]$NoArchive
)

$ErrorActionPreference = 'Stop'
$root = $PSScriptRoot
$publishDir = Join-Path $root 'publish\VFrames'
$distDir = Join-Path $root 'dist'
$staging = Join-Path $root 'obj\publish'
$resourcesRoot = Join-Path $root 'resources'
$languagesSource = Join-Path $resourcesRoot 'languages'
$guiProject = Join-Path $root 'src\VFrames.Gui\VFrames.Gui.csproj'
$cliProject = Join-Path $root 'src\VFrames.Cli\VFrames.Cli.csproj'
$languageFiles = @('en.json', 'uk.json', 'es.json', 'de.json')

function Assert-FileExists {
    param(
        [Parameter(Mandatory = $true)][string]$Path,
        [Parameter(Mandatory = $true)][string]$Description
    )

    if (-not (Test-Path -LiteralPath $Path -PathType Leaf)) {
        throw "$Description is missing: $Path"
    }
}

function Publish-Project {
    param(
        [Parameter(Mandatory = $true)][string]$ProjectPath,
        [Parameter(Mandatory = $true)][string]$Label,
        [Parameter(Mandatory = $true)][string]$StagingSubfolder,
        [Parameter(Mandatory = $true)][string]$ExeName
    )

    Write-Host "Publishing $Label..."
    $outputDir = Join-Path $staging $StagingSubfolder
    & dotnet publish $ProjectPath `
        -c Release -r win-x64 --self-contained true `
        -p:PublishSingleFile=true `
        -p:IncludeNativeLibrariesForSelfExtract=false `
        -p:DebugType=None -p:DebugSymbols=false `
        -o $outputDir --nologo | Out-Host
    if ($LASTEXITCODE -ne 0) {
        throw "Publishing $Label failed with exit code $LASTEXITCODE."
    }

    $publishedExe = Join-Path $outputDir $ExeName
    Assert-FileExists -Path $publishedExe -Description "Published $Label"
    return $publishedExe
}

# Validate static inputs before doing any expensive work.
Assert-FileExists -Path $guiProject -Description 'GUI project file'
Assert-FileExists -Path $cliProject -Description 'CLI project file'
Assert-FileExists -Path (Join-Path $resourcesRoot 'VFrames.ico') -Description 'Application icon'
Assert-FileExists -Path (Join-Path $root 'LICENSE') -Description 'LICENSE'
Assert-FileExists -Path (Join-Path $root 'THIRD-PARTY-NOTICES.txt') -Description 'Third-party notices'
Assert-FileExists -Path (Join-Path $root 'README.md') -Description 'README'
foreach ($languageFile in $languageFiles) {
    Assert-FileExists -Path (Join-Path $languagesSource $languageFile) -Description "Language catalog $languageFile"
}
$unexpectedLanguages = @(Get-ChildItem -LiteralPath $languagesSource -Filter '*.json' -File |
    Where-Object { $languageFiles -notcontains $_.Name })
if ($unexpectedLanguages.Count -gt 0) {
    $names = ($unexpectedLanguages | ForEach-Object { $_.Name }) -join ', '
    throw "Unexpected language catalog(s) in resources\languages: $names. Supported catalogs: $($languageFiles -join ', ')."
}

# Derive the release version and archive name from the GUI project.
[xml]$guiProjectXml = Get-Content -LiteralPath $guiProject -Raw
$version = @($guiProjectXml.Project.PropertyGroup | ForEach-Object { $_.Version } | Where-Object { $_ }) | Select-Object -First 1
if ([string]::IsNullOrWhiteSpace($version)) {
    throw 'Could not determine the version from VFrames.Gui.csproj.'
}
$archiveName = "VFrames-$version-win-x64.zip"
$archivePath = Join-Path $distDir $archiveName

if ([string]::IsNullOrWhiteSpace($FfmpegPath)) {
    $ffmpegCommand = Get-Command ffmpeg -ErrorAction SilentlyContinue
    if ($null -eq $ffmpegCommand) {
        throw 'FFmpeg was not found in PATH. Pass -FfmpegPath <path-to-ffmpeg.exe>.'
    }
    $FfmpegPath = $ffmpegCommand.Source
}
Assert-FileExists -Path $FfmpegPath -Description 'FFmpeg executable'
$ffmpegSource = (Resolve-Path -LiteralPath $FfmpegPath).Path

# Fresh build staging and archive.
if (Test-Path -LiteralPath $staging) {
    Remove-Item -LiteralPath $staging -Recurse -Force
}
New-Item -ItemType Directory -Path $staging -Force | Out-Null
if (Test-Path -LiteralPath $archivePath) {
    Remove-Item -LiteralPath $archivePath -Force
}

$guiExe = Publish-Project -ProjectPath $guiProject -Label 'VFrames.exe (GUI)' -StagingSubfolder 'gui' -ExeName 'VFrames.exe'
$cliExe = Publish-Project -ProjectPath $cliProject -Label 'VFrames-cli.exe (CLI)' -StagingSubfolder 'cli' -ExeName 'VFrames-cli.exe'

# Assemble the portable release folder from scratch.
if (Test-Path -LiteralPath $publishDir) {
    Remove-Item -LiteralPath $publishDir -Recurse -Force
}
New-Item -ItemType Directory -Path $publishDir -Force | Out-Null
$publishLanguages = Join-Path $publishDir 'languages'
New-Item -ItemType Directory -Path $publishLanguages -Force | Out-Null

Copy-Item -LiteralPath $guiExe -Destination (Join-Path $publishDir 'VFrames.exe') -Force
Copy-Item -LiteralPath $cliExe -Destination (Join-Path $publishDir 'VFrames-cli.exe') -Force
Copy-Item -LiteralPath $ffmpegSource -Destination (Join-Path $publishDir 'ffmpeg.exe') -Force
foreach ($languageFile in $languageFiles) {
    Copy-Item -LiteralPath (Join-Path $languagesSource $languageFile) -Destination (Join-Path $publishLanguages $languageFile) -Force
}
Copy-Item -LiteralPath (Join-Path $root 'LICENSE') -Destination (Join-Path $publishDir 'LICENSE') -Force
Copy-Item -LiteralPath (Join-Path $root 'THIRD-PARTY-NOTICES.txt') -Destination (Join-Path $publishDir 'THIRD-PARTY-NOTICES.txt') -Force
Copy-Item -LiteralPath (Join-Path $root 'README.md') -Destination (Join-Path $publishDir 'README.md') -Force

# Verify the files required to run and redistribute the release.
foreach ($required in @('VFrames.exe', 'VFrames-cli.exe', 'ffmpeg.exe', 'LICENSE', 'THIRD-PARTY-NOTICES.txt', 'README.md')) {
    Assert-FileExists -Path (Join-Path $publishDir $required) -Description "Release file $required"
}
foreach ($languageFile in $languageFiles) {
    Assert-FileExists -Path (Join-Path $publishLanguages $languageFile) -Description "Release language catalog $languageFile"
}
if (Test-Path -LiteralPath (Join-Path $publishDir 'settings.json')) {
    throw 'publish\VFrames must not contain a local settings.json file.'
}

if (-not $NoArchive) {
    if (-not (Test-Path -LiteralPath $distDir)) {
        New-Item -ItemType Directory -Path $distDir -Force | Out-Null
    }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    [System.IO.Compression.ZipFile]::CreateFromDirectory(
        $publishDir,
        $archivePath,
        [System.IO.Compression.CompressionLevel]::Optimal,
        $true)
    Assert-FileExists -Path $archivePath -Description 'Release archive'
}

try {
    Remove-Item -LiteralPath $staging -Recurse -Force
} catch {
    # The staging folder is inside obj and is safe to leave behind.
}

Write-Host ''
Write-Host "Release folder: $publishDir"
if (-not $NoArchive) {
    Write-Host "Release archive: $archivePath"
}
Write-Host 'Run VFrames.exe or VFrames-cli.exe from the release folder.'
