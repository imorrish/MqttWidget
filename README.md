# MqttWidget

Windows widget provider app that reads MQTT topics and renders them as Windows Widgets using Adaptive Cards.

## Current status

This repository is in active development.

Recent fixes completed:

1. Project upgraded to .NET 10 (`net10.0-windows10.0.22621.0`) with SDK pinned via `global.json`.
2. Manifest now includes an `Identity` element.
3. `MqttMonitorService` now implements MQTT connect/reconnect, topic subscription, payload parsing, and widget refresh updates.
4. Optional startup message debug logging is available via `Broker.EnableMessageDebugLogging`.
5. MVVM AOT warning cleanup completed (no `MVVMTK0045` warnings in current build).

Current known issue:

1. `dotnet run` may exit with code `1` for this WinUI/Widgets provider project depending on local packaging/runtime setup.

See `Troubleshooting` below for details.

## What the app does

- Hosts a Windows App SDK app with a settings UI.
- Registers a COM widget provider (`WidgetProvider`) for Windows Widgets.
- Stores broker and channel configuration in `appsettings.json`.
- Renders channel values as Adaptive Card templates:
  - `boolean`
  - `number`
  - `gauge`

## Project layout

Main project path:

- `MqttWidgetProvider/src`

Key files:

- `MqttWidgetProvider/src/MqttWidgetProvider.csproj` - target framework and package dependencies
- `MqttWidgetProvider/src/App.xaml.cs` - app host and service registration
- `MqttWidgetProvider/src/Program.cs` - background host entry point for provider activation
- `MqttWidgetProvider/src/WidgetProvider.cs` - Windows widget provider implementation
- `MqttWidgetProvider/src/Services/AdaptiveCardFactory.cs` - Adaptive Card generation
- `MqttWidgetProvider/src/Pages/SettingsPage.xaml` - configuration UI
- `MqttWidgetProvider/src/appsettings.json` - broker and channel config
- `MqttWidgetProvider/src/Package.appxmanifest` - app/widget registration manifest

## Requirements

- Windows 11 (Widgets support)
- .NET 10 SDK
- Visual Studio 2022 or recent MSBuild tooling with Windows App SDK support
- NuGet restore access

## Build

From repository root:

```powershell
dotnet build .\MqttWidgetProvider\src\MqttWidgetProvider.csproj -c Debug
```

Notes:

- Current code compiles successfully for `net10.0-windows10.0.22621.0` in this repository.
- The project sets `AppxMSBuildToolsPath` to a local Visual Studio Build Tools location to resolve Appx tasks for CLI builds on this machine.

## Run

From repository root:

```powershell
dotnet run --project .\MqttWidgetProvider\src\MqttWidgetProvider.csproj
```

Note:

- This project is a WinUI/Widgets provider and may require proper Windows app packaging/runtime context. If `dotnet run` exits with code `1`, use Visual Studio launch/debug for this project type.

## Deploy

Use `scripts/deploy-widget.ps1` from repository root to build an MSIX package and install/update it.

1. Enable Developer Mode in Windows.
2. Open PowerShell as Administrator.
3. Run one of the commands below.

### Quick deploy (build + install/update)

```powershell
.\scripts\deploy-widget.ps1
```

### Release deploy

```powershell
.\scripts\deploy-widget.ps1 -Configuration Release
```

### Build package only (no install)

```powershell
.\scripts\deploy-widget.ps1 -SkipInstall
```

### Deploy script options

- `-ProjectPath` Path to the `.csproj` to package.
- `-Configuration` Build configuration (`Debug` or `Release`).
- `-Platform` Platform target (`x64`).
- `-PackageDir` Output directory for generated package files.
- `-SkipInstall` Build/package only, skip `Add-AppxPackage`.

### Common examples

```powershell
# Package a specific project path
.\scripts\deploy-widget.ps1 -ProjectPath .\MqttWidgetProvider\src\MqttWidgetProvider.csproj

# Release build and install/update
.\scripts\deploy-widget.ps1 -Configuration Release

# Build package only into a custom folder
.\scripts\deploy-widget.ps1 -PackageDir .\artifacts\MyPackages -SkipInstall
```

### Custom package output folder

```powershell
.\scripts\deploy-widget.ps1 -PackageDir .\artifacts\MyPackages
```

### Update an existing installation

Rerun the same deploy command after making changes.
The script installs with force-update semantics, so the installed widget package is updated in place when the package identity matches.

### Deployment output

- Default package output folder: `artifacts/AppPackages`
- Script path: `scripts/deploy-widget.ps1`

If deployment fails, check the Troubleshooting section for Appx/MSIX tooling requirements.

### Manual install fallback

If you built with `-SkipInstall`, install the latest generated package manually:

```powershell
$pkg = Get-ChildItem .\artifacts\AppPackages -Recurse -File |
  Where-Object { $_.Extension -in '.msix', '.msixbundle', '.appx', '.appxbundle' } |
  Sort-Object LastWriteTime -Descending |
  Select-Object -First 1

Add-AppxPackage -Path $pkg.FullName -ForceUpdateFromAnyVersion
```

## Configuration

Configuration file:

- `MqttWidgetProvider/src/appsettings.json`

Example:

```json
{
  "Broker": {
    "Host": "mqtt.example.local",
    "Port": 8883,
    "UseTls": true,
    "EnableMessageDebugLogging": false,
    "ClientId": "mqtt-widget-provider",
    "Username": "widget-reader",
    "Password": "change-me",
    "KeepAliveSeconds": 30,
    "ReconnectDelaySeconds": 5
  },
  "Channels": [
    {
      "Id": "boiler-enable",
      "Title": "Boiler Enable",
      "Topic": "plant/boiler/enabled",
      "DisplayType": "boolean",
      "TrueText": "ON",
      "FalseText": "OFF",
      "WidgetSize": "medium"
    },
    {
      "Id": "flow-rate",
      "Title": "Flow Rate",
      "Topic": "plant/flow/lpm",
      "DisplayType": "gauge",
      "Min": 0,
      "Max": 500,
      "Unit": "L/min",
      "WidgetSize": "medium",
      "WarningLow": 100,
      "WarningHigh": 450
    },
    {
      "Id": "tank-temp",
      "Title": "Tank Temp",
      "Topic": "plant/tank/temp",
      "DisplayType": "number",
      "Unit": "deg C",
      "WidgetSize": "small"
    }
  ]
}
```

### Broker fields

- `Host`: MQTT broker host name or IP.
- `Port`: Broker port (1883 plain, 8883 TLS by convention).
- `UseTls`: Enable TLS transport.
- `EnableMessageDebugLogging`: Enables per-message topic/payload debug logs at startup.
- `ClientId`: MQTT client id.
- `Username` / `Password`: Optional credentials.
- `KeepAliveSeconds`: MQTT keepalive interval.
- `ReconnectDelaySeconds`: Delay between reconnect attempts.

### Channel fields

- `Id`: Unique channel id. Must match widget definition id in the manifest.
- `Title`: Display title.
- `Topic`: MQTT topic to subscribe to.
- `DisplayType`: `boolean`, `gauge`, or `number`.
- `Unit`: Optional unit suffix for numeric displays.
- `Min` / `Max`: Range for gauge rendering.
- `TrueText` / `FalseText`: Boolean display text.
- `WarningLow` / `WarningHigh`: Optional gauge warning thresholds.
- `WidgetSize`: Stored in config; card rendering currently uses adaptive content and does not branch on this value.

## Widget definition mapping

Widget routing depends on matching ids across:

1. `Package.appxmanifest` widget `<Definition Id="..." />`
2. `appsettings.json` channel `Id`
3. `WidgetProvider.ResolveChannel(definitionId)` lookup

If these ids do not match, widget updates for that definition will fail.

## Settings UI behavior

- Settings are edited in `SettingsPage`.
- Changes are debounced and saved to `appsettings.json` via `ConfigSaveScheduler`.
- Broker settings and channel rows are persisted.
- `ValidateServerCertificate`, `CaCertificatePath`, and `ApplyModeIndex` are currently UI-only and not persisted to config models.

## Troubleshooting

### dotnet run exits with code 1

This can occur for WinUI/Widgets provider projects when the local runtime/packaging launch context is incomplete for direct CLI execution.

Recommended approach:

- Launch/debug the project from Visual Studio with the appropriate Windows app tooling installed.

### Appx/MSIX task assembly not found (build-time)

Observed error:

```text
error MSB4062: The "Microsoft.Build.AppxPackage.RemovePayloadDuplicates" task could not be loaded...
Could not load file or assembly ...\AppxPackage\Microsoft.Build.AppxPackage.dll
```

Install or repair the Visual Studio build tooling that provides Appx/MSIX tasks, or set `AppxMSBuildToolsPath` to a valid Appx task folder.

## Next implementation tasks

1. Make `AppxMSBuildToolsPath` machine-agnostic for team/CI environments.
2. Add configurable MQTT QoS and optional retained-message handling behavior.
3. Expand dashboard to show live connection/subscription health.
4. Persist and apply currently UI-only TLS/certificate behavior settings.
