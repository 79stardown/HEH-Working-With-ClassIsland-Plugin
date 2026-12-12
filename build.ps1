param(
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
$project = Join-Path $PSScriptRoot "HWWCIP.csproj"
$output = Join-Path $PSScriptRoot "bin\$Configuration\net8.0"
$packageDirectory = Join-Path $PSScriptRoot "cipx"
$packagePath = Join-Path $packageDirectory "HWWCIP.cipx"

dotnet build $project -c $Configuration
if ($LASTEXITCODE -ne 0) {
    throw "HWWCIP build failed."
}

New-Item -ItemType Directory -Force $packageDirectory | Out-Null
if (Test-Path $packagePath) {
    Remove-Item -LiteralPath $packagePath -Force
}

Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($output, $packagePath)
Write-Host "Plugin package: $packagePath"
