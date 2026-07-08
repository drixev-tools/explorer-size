# Explorer Size

A lean, fast Windows desktop app that answers one question at a glance: **which folders are
eating my disk space?** Point it at a drive or folder and it presents a collapsible, searchable,
size-sorted, heat-mapped tree of folders — without ever freezing the UI or locking your files.

> Scope is **folders only**. Files are measured to produce folder totals but are never shown as
> individual tree nodes.

## Features

- Pick a drive or an arbitrary starting folder as the analysis root.
- Recursive folder sizes (sum of all contained file bytes), computed off the UI thread.
- Lazy, on-expand loading with a per-folder loading indicator.
- Sort siblings by size (largest/smallest first) and search folders by name.
- Heat-map background coloring by sibling-relative size to spotlight the biggest consumers.
- Open any folder in Windows File Explorer.
- Cancel a running scan at any time; partial results are preserved.
- Inaccessible items (permission denied, in use) are skipped and flagged, never fatal.

## Project layout

| Project | Description |
| --- | --- |
| `src/ExplorerSize.Core` | UI-agnostic scanning, sizing, drive enumeration, formatting, heat-map, and portable settings. Fully unit-tested. |
| `src/ExplorerSize.App` | WinUI 3 (Windows App SDK) desktop app (MVVM) that consumes Core. |
| `tests/ExplorerSize.Core.Tests` | xUnit tests for the Core library. |

## Prerequisites (development)

- Windows 10 (1809 / build 17763) or later.
- [.NET 9 SDK](https://dotnet.microsoft.com/download).
- The Windows App SDK is pulled in automatically via NuGet — no separate workload is required to
  build.

## Build & run

```powershell
# Build everything
dotnet build ExplorerSize.sln -c Debug

# Run the app (a RuntimeIdentifier is required for the self-contained WinUI app)
dotnet run --project src/ExplorerSize.App/ExplorerSize.App.csproj -r win-x64

# Run the Core unit tests
dotnet test tests/ExplorerSize.Core.Tests/ExplorerSize.Core.Tests.csproj
```

## Portable distribution (primary)

The app ships as a **portable, self-contained** build: it bundles both the .NET runtime and the
Windows App SDK runtime, so it runs by launching `ExplorerSize.exe` from an extracted folder on any
supported Windows machine — **no installer and no prerequisites**, and no administrator rights.

Produce a versioned portable zip with the documented publish script:

```powershell
# Default: win-x64
./build/publish.ps1

# Multiple architectures
./build/publish.ps1 -Runtimes win-x64,win-arm64
```

This writes `dist/ExplorerSize-<version>-<rid>.zip`. To use it:

1. Extract the zip anywhere (local disk, USB drive, etc.).
2. Run `ExplorerSize.exe`.

No .NET or Windows App SDK installation is needed on the target machine. Publish a separate zip per
CPU architecture (`win-x64`, `win-arm64`) since a single portable build is architecture-specific.

### Portable user state

Settings are stored portably in `settings.json` **next to the executable** when that location is
writable, so they travel with the folder. If the app folder is read-only (e.g., read-only media),
settings fall back to `%LOCALAPPDATA%\ExplorerSize`. No machine-wide registry entries are used.

## Optional installer (fallback)

The portable zip is the default. For environments that prefer a managed install (Start Menu entry,
uninstall support), an optional [Inno Setup](https://jrsoftware.org/isinfo.php) script is provided at
`installer/ExplorerSize.iss`. It packages the already self-contained published output, so the
installed app still needs no separate runtime.

```powershell
./build/publish.ps1 -Runtimes win-x64      # produce the published output first
iscc installer/ExplorerSize.iss            # compile the installer -> dist/installer
```

Use the installer only when portable/xcopy deployment is not acceptable for a given target.

## License

[MIT License](LICENSE). You may use, modify, and distribute this software freely, but you **must keep the author's copyright notice and license text** in any copy or substantial portion you redistribute.
