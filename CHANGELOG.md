# Changelog

All notable changes and upgrades in this fork are documented in this file.
Format follows [Keep a Changelog](https://keepachangelog.com/), and versioning follows [Semantic Versioning](https://semver.org/).

## [Unreleased]

## [5.3.5] - 2026-12-28

### Added
- **Visual Studio 2026 / Fluent UI system** (`PluginCore/DockPanelSuite/`, `FlashDevelop/`):
  - Added `FluentDrawHelper` (`PluginCore/DockPanelSuite/Helpers/FluentDrawHelper.cs`) with rounded geometry and vector glyph helpers, plus unit tests (`FluentDrawHelperTests.cs`).
  - Added `FluentIconButton` (`PluginCore/DockPanelSuite/Customization/FluentIconButton.cs`) for vector caption buttons.
  - Added **Visual Studio 2026 Fluent** themes (`FlashDevelop/Bin/Debug/Settings/Themes/`): **VS2026 Dark** (new default via `CURRENT`/`Default.fdi`), `VS2026Light.fdi`, `VS2026CoolSlate.fdi`, and `VS2026MysticalForest.fdi`.
- **Opt-in startup profiler** (`FD_PROFILE_STARTUP`): measures startup timings when enabled via environment variable.
- **Batch code formatter plugin** (`External/Plugins/CodeFormatterBatch/`):
  - Menu *Refactor → "Format documents in batch..."* — formats all open documents, all source files in the active project, or a selected folder recursively.
  - Runs asynchronously via `Task.Run` — does not block the UI or crash when processing multiple files at once.
  - Scintilla thread safety: marshals all operations on open documents to the UI thread via `BeginInvoke`; closed files are processed entirely on a background thread.
  - Progress bar, per-file result list (Formatted / Skipped / Failed + reason), final summary, and cooperative Cancel button (`CancellationToken`).
  - Safeguards: `try/finally` guarantees `EndUndoAction` always runs; snapshots settings on the UI thread before running in the background; catches errors per file.
- **Bundled Flex SDK 4.16.1** in `Tools\flexsdk` (31.1 MB lean package: `flex-sdk-description.xml` + 18 jars in `lib\` with `LICENSE`/`NOTICE`/`README` in `lib\external` and 14 localized `mxmlc_xx.jar` files removed, keeping default `mxmlc.jar` + `frameworks\{libs,rsls}` without `LICENSE`, `licenseParts`, `themes`, `javascript`, `locale`, `projects`, or `samples`). The app auto-detects the bundled SDK so F8 builds work out of the box; user-configured SDKs in Settings still take priority. `CI\build.cmd` includes a guarded copy step (`FLEX_HOME` env var, defaulting to `C:\FLEXSDK-4.16.1`, skipped if missing) with automatic pruning of license/notice files and `mxmlc_xx.jar`.
- **Refreshed `Tools\flexlibs`** from SDK 4.16.1 (player union 9.0–32.0 + newer AIR libs, preserving older versions) so fallback completion no longer uses outdated SWCs.
- **README.md** translated to Vietnamese and consolidated with build & packaging instructions (prerequisites, MSBuild build, NSIS installer + zip packaging, smoke tests, troubleshooting table, and repository layout).
- **This changelog** to track all future changes.

### Changed
- **Build system switched to AnyCPU** (`FlashDevelop/FlashDevelop.csproj`, `CI/build.cmd`):
  - Single-build configuration compatible with both x86 and x64 Windows.
  - Removed separate x86/x64 dual builds and simplified the CI pipeline to output one executable.
  - Updated README build instructions accordingly.
- **Cleared MSBuild MSB4011 warnings** (`FlashDevelop/FlashDevelop.csproj` + 8 tool projects):
  - Removed duplicate `<Import Project="Sdk.targets" Sdk="Microsoft.NET.Sdk" />` in SDK-style projects (`FlashDevelop`, `AppMan`, `AppManSA`, `ASDocGen`, `DiffUI`, `FDBuild`, `IconComposer`, `IconResources`).
- **VSCode Dark+ theme** (`External/Themes/FullThemes/VSCodeDarkTheme/`):
  - Dark theme matching VSCode Default Dark+ (`#1E1E1E` background, `#252526` sidebar, `#2D2D30` panels, `#D4D4D4` foreground, `#007ACC` accent, `#3E3E40` borders, `#264F78` selection) with styled scrollbars, dock panels, and menus.
- **VSCodeDark2026 theme** (`External/Themes/FullThemes/VSCodeDark2026Theme/`):
  - Layered VSCode 2026 palette (`#0F172A` navy workbench, `#1B2336` panels, `#1E293B` menus, `#22C55E` accent, `#475569` borders; syntax keywords `#60A5FA`, strings `#34D399`, numbers `#4ADE80`, classes `#22C55E`).
- **Eliminated 10s freeze when closing Batch Format mid-run** (`External/Plugins/CodeFormatterBatch/`):
  - Converted pipeline to async/await (`RunBatchAsync`, `ProcessOpenDocumentAsync`, `ProcessFileAsync`, `FormatSourceAsync`, `SafeUiInvokeAsync` using `TaskCompletionSource`). Closing the dialog while formatting now waits at most 2 seconds instead of 10 while the batch continues safely in the background (`SafeBeginInvoke`/`SafeUiInvoke` tolerate disposal).
- **DPI auto re-layout** when dragging between monitors with different scaling:
  - Added `FlashDevelop/Helpers/DpiRelayoutHelper.cs` handling `WM_DPICHANGED` to trigger `SuspendLayout`/`ResumeLayout` + `Invalidate(true)`.
  - Verified PerMonitorV2 manifest (2016 namespace for net48) in the built executable.
- **Structured error handling** (`FlashDevelop/Program.cs`):
  - Added `Application.ThreadException` handler for UI-thread errors alongside `AppDomain.UnhandledException`, logging stack traces to `ErrorManager.AddToLog` and showing a user-friendly dialog (with detailed stack trace in debug builds).
- **Light theme refresh**: updated `ComboBox.FlatStyle=Popup` and active document tab-strip color from `#FFBE3C` (orange) to `#0078D4` (VS blue) across `Themes/CURRENT`, `Default.fdi`, and `External/Themes/FullThemes/DefaultTheme/`.
- **Visual Studio 2026 default layout & tab strip** (`External/Plugins/LayoutManager/Resources/Default.fdl`, `FlashDevelop/MainForm.cs`, `PluginCore/DockPanelSuite/Customization/`):
  - Switched default layout from VS Code (with activity bar) to Visual Studio 2026 (no activity bar, right-docked explorer); set default locale to `en_US`, removed legacy themes (`DimGray`, `Obsidian`, `Thyleus`, `ThyleusV2`, `VSCodeDark`), and added `LightFlash.fdi`.
  - Set default active tab in `DockRight` (`Pane 0`) to **Project** and reordered tabs left to right as **Project, Files, Outline, Bookmarks**.
  - Updated document tabs to Fluent VS2026 style: rounded hover/menus, VS2026 accent, vector caption glyphs, card borders, vertically centered icon/text, removed top accent bar, and moved the close button (`×`) inside the active/hovered tab.
  - Aligned syntax palettes for 15 languages (`AS2`, `AS3`, `Batch`, `CPP`, `CSS`, `CSharp`, `HTML`, `Haxe`, `JScript`, `Loom`, `OCaml`, `Properties`, `Python`, `Text`, `XML`) to VS2026 Dark+ and synced title bar polarity with the active theme.
  - Updated `README.md`, `.gitignore`, and renamed strip renderers to `VSCodeAutoHideStrip`/`VSCodeDockPaneCaption`/`VSCodeDockPaneStrip`.
- Registered `CodeFormatterBatch` in `FlashDevelop.sln` (+26 lines).

### Performance
- **Startup & plugin loading**:
  - Enabled `ProfileOptimization` before `MainForm` is created (`FlashDevelop/Program.cs`); deferred old state cleanup and smart dialog initialization.
  - Skipped `GetTypes()` on dependency DLLs that do not reference `PluginCore`.
- **Theme, UI & runtime**:
  - Cached parsed theme colors and `PropertyInfo` lookups, skipping missing keys.
  - Pre-parsed toolbar flags and avoided repeated `Document` array allocations in `UpdateUI`.
  - Fixed handle leaks in breadcrumbs, halved `FilePoll` stat calls, and passed text directly for EOL detection.
- **Editor**:
  - Cached document encoding metadata instead of reading disk repeatedly in `UpdateUI`.
  - Lazily created `SplitSci2` until a document view is split.

### Fixed
- **Startup white flashes and pane resize jitter** (`FlashDevelop/MainForm.cs`, `FlashDevelop/Managers/ThemeManager.cs`, `FlashDevelop/Docking/TabbedDocument.cs`, `External/Plugins/OutputPanel/PluginUI.cs`, `External/Plugins/ProjectManager/Controls/TreeView/ProjectTreeView.cs`):
  - Applied dark/light title bar polarity in `MainForm.OnHandleCreated` so the first frame matches the active theme.
  - Applied saved window bounds and `WindowState` via `ApplyInitialWindowBounds()` before handle creation to prevent a `Normal → Maximized` jump.
  - Locked `StatusStrip` and `toolStripProgressBar` heights (`AutoSize = false`) so `Parsing...`/`Cache...` progress updates do not resize docked panes vertically.
  - Set shell `BackColor` on `MainForm` and `DockPanel`, added `ThemeManager.PreThemeControls(this)` right after `LayoutManager.BuildLayoutSystems(...)`, and deferred `WalkControls` repaint during startup (`refresh: false`).
  - Initialized `TabbedDocument`, `OutputPanel`, and `ProjectTreeView` background colors from the active theme instead of hardcoded white / `SystemColors.Window`.
- **In-tab close button hover tracking** (`VSCodeDockPaneStrip.cs`): tracked the pointer in `OnMouseMove` so the close button follows hovered tabs.
- **Null crash when adding highlights** (`PluginCore/ScintillaNet/ScintillaControl.cs`): guarded `SplitSci2` in `AddHighlights` against `null` on single-editor documents.
- **`ProfileOptimization` startup order** (`FlashDevelop/Program.cs`): started before `MainForm` exists so Multicore JIT profiles take effect immediately.

### Verified
- Full solution build `msbuild FlashDevelop.sln /p:Configuration=Release /t:Build` → exit 0.
- NSIS installer + portable zip packaging succeeded (`FlashDevelop/Installer/Binary/`).
- Cross-review: 2 independent verifiers confirmed the thread-safety fixes (dialog close deadlock and unclosed undo action on error).

### Known Issues
- PerMonitorV2 does not automatically re-layout WinForms controls when dragging between monitors with different DPI on net48 — manual testing at 150% scaling is recommended.
