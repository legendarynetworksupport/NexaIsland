param(
    [string]$Version = '0.10.2',
    [string]$InformationalVersion = '',
    [switch]$EnableSpotifyBusinessIntegration
)

$ErrorActionPreference = 'Stop'
$project = Join-Path $PSScriptRoot 'NexaIsland.csproj'
$output = Join-Path $PSScriptRoot 'publish'

Write-Host "Building Nexa Island $Version for Windows x64..." -ForegroundColor Cyan
$dotnet = Get-Command dotnet -ErrorAction SilentlyContinue
if (-not $dotnet) {
    throw '.NET 10 SDK is not installed. Install it from https://dotnet.microsoft.com/download/dotnet/10.0'
}
if (-not (Test-Path $project)) {
    throw "Project file not found: $project"
}
$sdkVersion = (& dotnet --version).Trim()
if (-not $sdkVersion.StartsWith('10.', [StringComparison]::Ordinal)) {
    throw "Nexa Island targets .NET 10, but the active SDK is $sdkVersion. Install/select a 10.0 SDK."
}
if ($Version -notmatch '^\d+\.\d+\.\d+(-[0-9A-Za-z.-]+)?$') {
    throw "Version '$Version' is not a valid three-part semantic version."
}
if ([string]::IsNullOrWhiteSpace($InformationalVersion)) {
    $InformationalVersion = $Version
}

if (Test-Path $output) {
    Remove-Item $output -Recurse -Force
}
New-Item -ItemType Directory -Path $output -Force | Out-Null

dotnet restore $project -r win-x64
if ($LASTEXITCODE -ne 0) { throw 'NuGet restore failed.' }

dotnet publish $project -c Release -r win-x64 --self-contained true `
    -p:Version=$Version `
    -p:InformationalVersion=$InformationalVersion `
    -p:PublishSingleFile=true `
    -p:PublishTrimmed=false `
    -p:InvariantGlobalization=false `
    -p:IncludeNativeLibrariesForSelfExtract=true `
    -p:EnableCompressionInSingleFile=true `
    -p:EnableSpotifyBusinessIntegration=$($EnableSpotifyBusinessIntegration.IsPresent.ToString().ToLowerInvariant()) `
    -p:DebugType=none `
    -p:DebugSymbols=false `
    -o $output
if ($LASTEXITCODE -ne 0) { throw 'Build/publish failed.' }

$exe = Join-Path $output 'NexaIsland.exe'
if (-not (Test-Path $exe)) { throw "Expected output not found: $exe" }
$sizeMb = [math]::Round((Get-Item $exe).Length / 1MB, 2)
Write-Host "SUCCESS: $exe ($sizeMb MB)" -ForegroundColor Green
