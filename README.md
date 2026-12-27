# FlashDevelop (Fork)

Fork tiếp tục phát triển từ [fdorg/flashdevelop](https://github.com/fdorg/flashdevelop) — dự án gốc đã ngừng hoạt động. Fork này tập trung vào hiệu năng, độ ổn định và trải nghiệm người dùng trên nền .NET Framework 4.8 (WinForms).

**Giấy phép:** MIT  
**Phát triển tại:** [duyplus/flashdevelop](https://github.com/duyplus/flashdevelop)

## Tính năng chính

- Hỗ trợ tốt nhất cho phát triển Flash ActionScript (2 & 3) và [Haxe](https://haxe.org/)
- Code completion, code generation, biên dịch và debug Flash
- Tích hợp source control (SVN, Git, Mercurial)
- Tasks/Todo, snippets, XML/HTML/CSS completion
- Zen-coding tích hợp cho HTML
- Plugin system mở rộng

## Tải xuống

- [Bản build từ source](/FlashDevelop/Installer/Binary/) (xem hướng dẫn bên dưới)
- [Các bản phát hành chính thức của dự án gốc](/Releases/)

## Yêu cầu môi trường

| Công cụ | Bắt buộc | Ghi chú |
|---------|----------|---------|
| Visual Studio 2019+ hoặc Build Tools | ✅ | Workload: **.NET desktop development** + MSBuild |
| .NET Framework 4.8 Developer Pack | ✅ | Toàn bộ solution target `net48` |
| NuGet | ✅ | `nuget restore FlashDevelop.sln` hoặc `dotnet restore` |
| NSIS (`makensis.exe`) | ✅ khi đóng gói installer | Cài từ [nsis.sourceforge.io](https://nsis.sourceforge.io/Download) |
| 7-Zip (`7z.exe`) | ✅ khi tạo zip portable | Mặc định: `C:\Program Files\7-Zip\` |

## Hướng dẫn build

### Build nhanh (không đóng gói)

```powershell
# Khôi phục packages
nuget restore FlashDevelop.sln

# Build toàn bộ solution (AnyCPU — tự tương thích x86/x64)
msbuild FlashDevelop.sln /p:Configuration=Release /p:Platform="Any CPU" /t:Build
```

**Kết quả:** `FlashDevelop\Bin\Debug\FlashDevelop.exe` (chạy được trên cả 32-bit và 64-bit Windows)

> **Lưu ý:** Installer NSIS đóng gói từ `FlashDevelop\Bin\Debug\*`. Build Debug cũng được nhưng Release nhẹ hơn (không pdb, tối ưu hơn).

### Đóng gói installer

Theo thứ tự trong `CI/build.cmd`:

```powershell
# 1. Stamp version (tùy chọn)
$env:APPVEYOR_BUILD_NUMBER = "1"
cmd /c SetVersion.bat

# 2. Build Debug (cấu hình nuôi installer)
msbuild FlashDevelop.sln /p:Configuration=Debug /p:Platform="Any CPU" /t:Rebuild

# 3. Tạo installer NSIS
& "C:\Program Files (x86)\NSIS\makensis.exe" FlashDevelop\Installer\Installer.nsi

# 4. Tạo zip portable
& "C:\Program Files\7-Zip\7z.exe" a -tzip FlashDevelop\Installer\Binary\FlashDevelop.zip .\FlashDevelop\Bin\Debug\* "-xr!.empty"
```

**Sản phẩm:**

| File | Mô tả |
|------|-------|
| `FlashDevelop\Installer\Binary\FlashDevelop.exe` | Installer NSIS (~32 MB) |
| `FlashDevelop\Installer\Binary\FlashDevelop.zip` | Bản portable giải nén chạy trực tiếp |

## Smoke-test sau khi build

1. Chạy `FlashDevelop\Bin\Debug\FlashDevelop.exe` — app mở, không crash
2. Mở project mẫu trong `Bin\Debug\Projects\` — tree view hiển thị đúng
3. Bấm **F8** (Build Project) — status bar hiện "Build Started" → "Build Succeeded/Failed"
4. Test plugin mới: **Refactor → "Format documents in batch..."** (plugin `CodeFormatterBatch`)

## Xử lý sự cố thường gặp

| Vấn đề | Nguyên nhân | Giải pháp |
|--------|-------------|-----------|
| `makensis` không nhận diện | Chưa cài NSIS / chưa vào PATH | Cài NSIS, dùng đường dẫn đầy đủ |
| Build lỗi `CS0246` thiếu type | Thiếu .NET 4.8 SDK | Cài .NET Framework 4.8 Developer Pack |
| App chạy nhưng thiếu plugin | Plugin chưa build / chưa copy vào `Bin\Debug\Plugins` | Build solution đầy đủ |
| F8 chỉ hiện "Build Started" rồi đứng | Thiếu Flex SDK / sai cấu hình project | Kiểm tra `Tools\fdbuild\fdbuild.exe` + cấu hình SDK |

## Cấu trúc repo

```
FlashDevelop.sln              — Solution chính (app + PluginCore + ~35 plugins)
FlashDevelop/                 — Ứng dụng chính (WinForms, net48)
  Bin/Debug/                  — Đầu ra build
  Properties/Program.manifest — DPI PerMonitorV2
PluginCore/                   — Core library + ScintillaNet + DockPanelSuite
External/Plugins/             — Các plugins (CodeFormatter, CodeFormatterBatch, ...)
External/Themes/              — Theme nguồn
FlashDevelop/Installer/       — Installer.nsi + Binary/
CI/build.cmd                  — Quy trình build + đóng gói CI
Releases/                     — Các bản release chính thức
```

## Đóng góp

Đọc ghi chú đóng góp từ [CONTRIBUTING.md](https://github.com/fdorg/flashdevelop/blob/development/CONTRIBUTING.md).