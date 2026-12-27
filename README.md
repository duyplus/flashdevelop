# FlashDevelop (Fork)

A fork continuing development from [fdorg/flashdevelop](https://github.com/fdorg/flashdevelop) — the original project has been discontinued. This fork focuses on performance, stability, and user experience on .NET Framework 4.8 (WinForms).

**License:** MIT  
**Development:** [duyplus/flashdevelop](https://github.com/duyplus/flashdevelop)

## Key Features

- Best-in-class support for Flash ActionScript (2 & 3) and [Haxe](https://haxe.org/) development
- Code completion, code generation, Flash compilation, and debugging
- Built-in source control integration (SVN, Git, Mercurial)
- Tasks/Todo, snippets, XML/HTML/CSS completion
- Integrated Zen-coding for HTML
- Extensible plugin system

## Downloads

- [Builds from source](/FlashDevelop/Installer/Binary/) (see instructions below)
- [Official releases of the original project](/Releases/)

## Prerequisites

| Tool | Required | Notes |
|------|----------|-------|
| Visual Studio 2019+ or Build Tools | ✅ | Workload: **.NET desktop development** + MSBuild |
| .NET Framework 4.8 Developer Pack | ✅ | Entire solution targets `net48` |
| NuGet | ✅ | `nuget restore FlashDevelop.sln` or `dotnet restore` |
| NSIS (`makensis.exe`) | ✅ | Install from [nsis.sourceforge.io](https://nsis.sourceforge.io/Download) (for packaging the installer) |
| 7-Zip (`7z.exe`) | ✅ | Default: `C:\Program Files\7-Zip\` (for creating portable zip) |

## Build Instructions

### Quick Build (no packaging)

```powershell
# Restore packages
nuget restore FlashDevelop.sln

# Build the entire solution (AnyCPU — compatible with x86/x64)
msbuild FlashDevelop.sln /p:Configuration=Release /p:Platform="Any CPU" /t:Build
```

**Output:** `FlashDevelop\Bin\Debug\FlashDevelop.exe` (runs on both 32-bit and 64-bit Windows)

> **Note:** The NSIS installer packages files from `FlashDevelop\Bin\Debug\*`. Building Debug works as well, though Release is smaller (no pdb, more optimized).

### Packaging the Installer

Following the sequence in `CI/build.cmd`:

```powershell
# 1. Stamp version (optional)
$env:APPVEYOR_BUILD_NUMBER = "1"
cmd /c SetVersion.bat

# 2. Build Debug (configuration used by the installer)
msbuild FlashDevelop.sln /p:Configuration=Debug /p:Platform="Any CPU" /t:Rebuild

# 3. Create NSIS installer
& "C:\Program Files (x86)\NSIS\makensis.exe" FlashDevelop\Installer\Installer.nsi

# 4. Create portable zip
& "C:\Program Files\7-Zip\7z.exe" a -tzip FlashDevelop\Installer\Binary\FlashDevelop.zip .\FlashDevelop\Bin\Debug\* "-xr!.empty"
```

**Artifacts:**

| File | Description |
|------|-------------|
| `FlashDevelop\Installer\Binary\FlashDevelop.exe` | NSIS installer |
| `FlashDevelop\Installer\Binary\FlashDevelop.zip` | Portable archive (extract and run) |

## Troubleshooting

| Issue | Cause | Solution |
|-------|-------|----------|
| `makensis` not recognized | NSIS not installed / not in PATH | Install NSIS and use the full path |
| Build error `CS0246` missing type | Missing .NET 4.8 SDK | Install .NET Framework 4.8 Developer Pack |
| App runs but plugins are missing | Plugins not built / not copied to `Bin\Debug\Plugins` | Build the full solution |
| F8 hangs at "Build Started" | Missing Flex SDK / misconfigured project | Check `Tools\fdbuild\fdbuild.exe` and SDK settings |

## Repository Structure

```
FlashDevelop.sln              — Main solution (app + PluginCore + ~35 plugins)
FlashDevelop/                 — Main application (WinForms, net48)
  Bin/Debug/                  — Build output
  Properties/Program.manifest — DPI PerMonitorV2
PluginCore/                   — Core library + ScintillaNet + DockPanelSuite
External/Plugins/             — Plugins (CodeFormatter, CodeFormatterBatch, ...)
External/Themes/              — Theme sources
FlashDevelop/Installer/       — Installer.nsi + Binary/
CI/build.cmd                  — CI build & packaging script
Releases/                     — Official releases
```

## Contributing

Read the contribution guidelines in [CONTRIBUTING.md](https://github.com/fdorg/flashdevelop/blob/development/CONTRIBUTING.md).
