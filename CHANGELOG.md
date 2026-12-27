# Changelog

Tất cả các chỉnh sửa và nâng cấp của fork này được ghi lại trong file này.
Định dạng theo chuẩn [Keep a Changelog](https://keepachangelog.com/), phiên bản theo [Semantic Versioning](https://semver.org/).

## [Unreleased]

### Thêm mới
- **Plugin format code hàng loạt** (`External/Plugins/CodeFormatterBatch/`):
  - Menu *Refactor → "Format documents in batch..."* — format tất cả document đang mở,
    toàn bộ source file của project hiện tại, hoặc folder tùy chọn (đệ quy).
  - Chạy nền bằng `Task.Run` — không khóa UI, không crash khi xử lý nhiều file cùng lúc.
  - An toàn Scintilla: mọi thao tác với document đang mở marshal về UI thread qua `BeginInvoke`;
    file đã đóng xử lý hoàn toàn ở background thread.
  - Progress bar, danh sách kết quả từng file (Formatted / Skipped / Failed + lý do),
    summary cuối, nút Cancel (hủy hợp tác qua CancellationToken).
  - Bảo vệ: `try/finally` đảm bảo `EndUndoAction` luôn chạy; snapshot settings trên UI thread
    trước khi chạy nền; bắt lỗi riêng từng file.
- **Nhúng Flex SDK 4.16.1** vào `Tools\flexsdk` (31.1 MB, lean: chỉ `flex-sdk-description.xml` + `lib\` 18 jar (đã xóa LICENSE/NOTICE/README trong `lib\external` và 14 file `mxmlc_xx.jar` localized — chỉ giữ `mxmlc.jar` mặc định) + `frameworks\{libs,rsls}` — đã loại LICENSE, licenseParts, themes, javascript, locale, projects, samples). App tự phát hiện SDK nhúng → F8 build chạy ngay không cần gán SDK; SDK người dùng thêm trong Settings vẫn được ưu tiên. `CI\build.cmd` thêm bước copy SDK có guard (FLEX_HOME env, default `C:\FLEXSDK-4.16.1`, skip khi thiếu source) + tự prune file license/notice + `mxmlc_xx.jar`.
- **Refresh `Tools\flexlibs`** từ SDK 4.16.1 (player union 9.0–32.0 + air mới, giữ phiên bản cũ) — fallback completion không còn dùng swc cũ.
- **README.md** dịch sang tiếng Việt + gộp hướng dẫn build & đóng gói
  (yêu cầu môi trường, build MSBuild, đóng gói installer NSIS + zip, smoke-test,
  bảng xử lý sự cố, cấu trúc repo).
- **Changelog** này — mọi thay đổi sau này sẽ được ghi vào đây.

### Nâng cấp
- **Build system chuyển sang AnyCPU** (`FlashDevelop/FlashDevelop.csproj`, `CI/build.cmd`):
  - Cấu hình build tự động tương thích cả x86 và x64 (single exe, auto-compatible)
  - Loại bỏ dual-build (x86 + x64) — chỉ build một lần, exe chạy được trên mọi Windows
  - CI pipeline đơn giản hơn: bỏ bước build x86 riêng, rename chỉ còn 1 exe
  - README cập nhật hướng dẫn build theo hướng dẫn mới
- **Sửa MSBuild warning MSB4011** (`FlashDevelop/FlashDevelop.csproj` + 8 tools projects):
  - Xóa duplicate `<Import Project="Sdk.targets" Sdk="Microsoft.NET.Sdk" />` trong các SDK-style projects
  - Projects affected: FlashDevelop, AppMan, AppManSA, ASDocGen, DiffUI, FDBuild, IconComposer, IconResources
  - Build output sạch hơn: từ nhiều warnings xuống 0 warnings
- **VSCode Dark+ theme** (`External/Themes/FullThemes/VSCodeDarkTheme/`):
  - Theme dark mode giống VSCode Default Dark+ với bảng màu chuẩn
  - Background: `#1E1E1E` (chính), `#252526` (sidebar), `#2D2D30` (panels)
  - Text: `#D4D4D4` (chính), accent `#007ACC` (tabs, links)
  - Borders: `#3E3E40`, selection `#264F78`
  - Custom scrollbars, dock panels, menus all styled
  - Không sửa code — chỉ tạo file `.fdi` qua theme system có sẵn
  - **Set as default**: CURRENT file trỏ đến VSCodeDark.fdi → app khởi động với theme mới ngay
- **VSCodeDark2026 theme (mặc định mới)** (`External/Themes/FullThemes/VSCodeDark2026Theme/`):
  - Design system theo VSCode 2026 Theme Refresh — layered hierarchy (Workbench/Tools/Actions)
  - Background deep navy `#0F172A`, panels `#1B2336`, menus `#1E293B`
  - Accent xanh lá `#22C55E` cho actions, borders `#475569`
  - Syntax: keywords `#60A5FA`, strings `#34D399`, numbers `#4ADE80`, classes `#22C55E`
  - Explicit `AccentColor=#22C55E` key → renderer picks up green accent automatically
  - Dark title bar, MenuStrip dark, editor dark by default
- **Hết freeze 10s khi đóng dialog Batch Format giữa chừng** (`External/Plugins/CodeFormatterBatch/`):
  chuyển toàn bộ pipeline sang async/await (`RunBatchAsync`, `ProcessOpenDocumentAsync`,
  `ProcessFileAsync`, `FormatSourceAsync`, `SafeUiInvokeAsync` dùng `TaskCompletionSource`);
  khi đóng form giữa lúc đang format chỉ chờ tối đa 2 giây thay vì 10 — form đóng ngay,
  batch tiếp tục chạy nền an toàn (`SafeBeginInvoke`/`SafeUiInvoke` đã tolerate disposal).
- **DPI auto re-layout** khi kéo cửa sổ giữa màn hình khác tỷ lệ:
  thêm `FlashDevelop/Helpers/DpiRelayoutHelper.cs` handle `WM_DPICHANGED`,
  tự động trigger `SuspendLayout`/`ResumeLayout` + `Invalidate(true)` để re-render UI nét.
- **Structured error handling** (`FlashDevelop/Program.cs`):
  thêm `Application.ThreadException` handler cho UI thread errors,
  log stack trace vào `ErrorManager.AddToLog` và show user-friendly dialog
  (debug builds hiển thị stack trace chi tiết). Cải thiện từ chỉ có 
  `AppDomain.UnhandledException` sang full coverage.
  (namespace 2016, đúng chuẩn net48) — giao diện nét, không bị mờ trên màn hình có tỷ lệ
  hoặc màn hình thứ hai. Đã xác minh byte-level trong exe đã build.
- **Theme sáng** giữ nguyên, làm mới nhẹ: `ComboBox.FlatStyle=Popup` và màu tab-strip
  document active `#FFBE3C` (cam) → `#0078D4` (xanh VS). Áp dụng cho cả `Themes/CURRENT`
  (runtime) và `Default.fdi` (nguồn), bao gồm cả `External/Themes/FullThemes/DefaultTheme/`.
- `FlashDevelop.sln` đăng ký project `CodeFormatterBatch` (+26 dòng, không sửa gì khác).

### Đã kiểm tra
- Build toàn solution `msbuild FlashDevelop.sln /p:Configuration=Release /t:Build` → exit 0.
- Đóng gói installer NSIS + zip portable thành công (`FlashDevelop/Installer/Binary/`).
- Review chéo: 2 verifier độc lập xác nhận các fix thread-safety
  (deadlock khi đóng dialog giữa chừng, undo action hở khi apply lỗi) là thật.

### Known issues (có sẵn của repo gốc, chưa sửa)
- PerMonitorV2 không tự re-layout khi kéo cửa sổ giữa các màn hình khác DPI
  (net48 WinForms không hỗ trợ tự động) — cần test thủ công ở 150%.