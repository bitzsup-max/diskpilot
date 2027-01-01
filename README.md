# DiskPilot

Free Windows utility that finds old temporary files and removes them after you confirm.
Eight cleanup categories, each opt-in per session. No telemetry, no background service, no bundled offers.

Official site: https://diskpilot.info

## What it cleans

- temporary files of the current user (files older than 24 hours)
- Explorer thumbnail cache
- Windows Error Reporting archives
- Chrome and Microsoft Edge browser caches
- recent documents shortcut list
- Windows Update downloads (admin rights)
- Recycle Bin

## Safety rules

- files younger than 24 hours are never touched
- files in use are skipped and counted separately
- every run needs explicit confirmation
- no registry writes, no services, no network access

## Requirements

Windows 10/11, 64-bit. .NET 8 SDK for building.

## Build

```powershell
dotnet publish .\DiskPilot.csproj -c Release -r win-x64 --self-contained true `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true `
  -p:DebugType=None -p:DebugSymbols=false
