param(
    [string]$ProjectPath = ".\MqttWidgetProvider\src\MqttWidgetProvider.csproj",
    [ValidateSet("Debug", "Release")]
    [string]$Configuration = "Debug",
    [ValidateSet("x64")]
    [string]$Platform = "x64",
    [string]$PackageDir = ".\artifacts\AppPackages",
    [switch]$SkipInstall
)

Set-StrictMode -Version Latest
$ErrorActionPreference = "Stop"

function Write-Step {
    param([string]$Message)
    Write-Host "[deploy-widget] $Message" -ForegroundColor Cyan
}

function Fail {
    param([string]$Message)
    Write-Host "[deploy-widget] ERROR: $Message" -ForegroundColor Red
    exit 1
}

try {
    if (-not (Get-Command dotnet -ErrorAction SilentlyContinue)) {
        Fail "dotnet SDK is not available in PATH."
    }

    $resolvedProjectPath = (Resolve-Path $ProjectPath).Path

    if (-not (Test-Path $PackageDir)) {
        New-Item -Path $PackageDir -ItemType Directory | Out-Null
    }

    $resolvedPackageDir = (Resolve-Path $PackageDir).Path

    Write-Step "Building and packaging project: $resolvedProjectPath"

    $msbuildArgs = @(
        "msbuild",
        $resolvedProjectPath,
        "/t:Clean,Restore,Build",
        "/p:Configuration=$Configuration",
        "/p:Platform=$Platform",
        "/p:RuntimeIdentifier=win-$Platform",
        "/p:GenerateAppxPackageOnBuild=true",
        "/p:EnableMsixTooling=true",
        "/p:UapAppxPackageBuildMode=SideloadOnly",
        "/p:AppxBundle=Never",
        "/p:AppxPackageDir=$resolvedPackageDir\\"
    )

    & dotnet @msbuildArgs
    if ($LASTEXITCODE -ne 0) {
        Fail "Build/package step failed."
    }

    $package = Get-ChildItem -Path $resolvedPackageDir -Recurse -File |
        Where-Object { $_.Extension -in ".msix", ".msixbundle", ".appx", ".appxbundle" } |
        Sort-Object -Property LastWriteTime -Descending |
        Select-Object -First 1

    if (-not $package) {
        Fail "No MSIX/AppX package was produced under $resolvedPackageDir."
    }

    Write-Step "Package created: $($package.FullName)"

    if ($SkipInstall) {
        Write-Step "SkipInstall is set. Build/package complete."
        exit 0
    }

    Write-Step "Installing or updating package..."
    Add-AppxPackage -Path $package.FullName -ForceUpdateFromAnyVersion -ErrorAction Stop

    Write-Step "Deployment complete."
}
catch {
    Fail $_.Exception.Message
}
