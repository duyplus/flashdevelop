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
- **DPI PerMonitorV2** trong `FlashDevelop/Properties/Program.manifest`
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
- Cảnh báo `No localized string found: Info.MTASCRunning` (và tương tự) khi mở app:
  ~898/1865 key trong `PluginCore/PluginCore/Resources/en_US.resx` không được nhúng hết
  vào `PluginCore.dll` khi build — vấn đề resource generation có sẵn, không ảnh hưởng
  chức năng chính.
- `batchTask.Wait(10000)` trên UI thread khi đóng dialog giữa lúc đang format:
  freeze tối đa 10s (có giới hạn, không deadlock) — chấp nhận được, ghi nhận để nâng cấp sau.
- PerMonitorV2 không tự re-layout khi kéo cửa sổ giữa các màn hình khác DPI
  (net48 WinForms không hỗ trợ tự động) — cần test thủ công ở 150%.