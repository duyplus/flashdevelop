FlashDevelop (fork)
============

Đây là bản fork từ [fdorg/flashdevelop](https://github.com/fdorg/flashdevelop) (dự án gốc đã ngừng phát triển, website không còn hoạt động) — được fork lại để tiếp tục phát triển, nâng cấp giao diện và cải thiện hiệu năng trên nền .NET Framework 4.8 (WinForms).

Fork này được phát triển tại [duyplus/flashdevelop](https://github.com/duyplus/flashdevelop).

FlashDevelop là một trình soạn thảo mã nguồn mở miễn phí (giấy phép MIT).

FlashDevelop hỗ trợ tốt nhất cho phát triển Flash ActionScript (2 và 3) và [Haxe](https://haxe.org/): code completion & code generation nhanh, biên dịch dự án & debug Flash, nhiều mẫu dự án, khám phá SWF/SWC, v.v.

Nói chung, FlashDevelop là một IDE tuyệt vời cho web developer với tích hợp source-control (svn, git, mercurial), tasks/todo, snippets, XML/HTML/CSS completion và zen-coding tích hợp cho HTML.

Tải xuống
--------

* [Bản build từ source](/FlashDevelop/Installer/Binary/) (xem hướng dẫn build bên dưới)
* [Bản phát hành chính thức của dự án gốc](/Releases/)

Nền tảng
--------

* Ứng dụng Microsoft Windows [.NET 4.8](https://dotnet.microsoft.com/download/dotnet-framework/net48) cho Windows 7, 8.1 và 10
* Tương thích Mac OSX/Linux bằng phần mềm ảo hóa hoặc Wine/CrossOver
* Công cụ hỗ trợ Mac OSX/Linux gốc (Qt) có sẵn để cải thiện tích hợp OS

Hướng dẫn build & đóng gói
--------

### Yêu cầu môi trường

| Công cụ | Bắt buộc | Ghi chú |
|---------|----------|---------|
| Visual Studio 2019 trở lên (hoặc Build Tools) | ✅ | Cần workload **.NET desktop development** + MSBuild |
| .NET Framework 4.8 Developer Pack | ✅ | Toàn bộ solution target `net48` |
| NuGet | ✅ | `nuget restore FlashDevelop.sln` (hoặc `dotnet restore`) |
| **NSIS** (`makensis.exe`) | ✅ khi đóng gói installer | Cài từ [nsis.sourceforge.io](https://nsis.sourceforge.io/Download); mặc định ở `C:\Program Files (x86)\NSIS\` |
| **7-Zip** (`7z.exe`) | ✅ khi tạo zip portable | Mặc định ở `C:\Program Files\7-Zip\` |

### Build nhanh (không đóng gói)

Mở **Developer PowerShell for VS** (hoặc terminal có MSBuild trong PATH), chạy từ thư mục gốc repo:

```powershell
# 1. Khôi phục gói NuGet
nuget restore FlashDevelop.sln
# hoặc: dotnet restore FlashDevelop.sln

# 2. Build toàn bộ solution (Release x86 — cấu hình chuẩn của installer)
msbuild FlashDevelop.sln /p:Configuration=Release /p:Platform=x86 /t:Build

# Kết quả chạy standalone:
# FlashDevelop\Bin\Debug\FlashDevelop.exe (32-bit)
# FlashDevelop\Bin\Debug\FlashDevelop64.exe (64-bit)
```

> **Lưu ý:** Installer NSIS đóng gói từ `FlashDevelop\Bin\Debug\*` — build Debug cũng được,
> nhưng bản Release nhẹ hơn (không pdb, tối ưu hơn).

### Đóng gói installer (file cài đặt duy nhất)

Theo đúng thứ tự trong `CI/build.cmd`:

```powershell
# 1. Stamp version (tùy chọn — CI dùng biến AppVeyor, local có thể bỏ qua)
$env:APPVEYOR_BUILD_NUMBER = "1"
cmd /c SetVersion.bat

# 2. Build (Debug — cấu hình nuôi installer)
msbuild FlashDevelop.sln /p:Configuration=Debug /p:Platform="Any CPU" /t:Rebuild
msbuild FlashDevelop.sln /p:Configuration=Debug /p:Platform=x86 /t:FlashDevelop

# 3. Tạo installer NSIS
& "C:\Program Files (x86)\NSIS\makensis.exe" FlashDevelop\Installer\Installer.nsi

# 4. Tạo zip portable
& "C:\Program Files\7-Zip\7z.exe" a -tzip FlashDevelop\Installer\Binary\FlashDevelop.zip .\FlashDevelop\Bin\Debug\* -xr!.empty
```

**Sản phẩm:**

| File | Nội dung |
|------|----------|
| `FlashDevelop\Installer\Binary\FlashDevelop.exe` | Installer NSIS (~32 MB, cài vào `C:\Program Files\FlashDevelop\`) |
| `FlashDevelop\Installer\Binary\FlashDevelop.zip` | Bản portable giải nén chạy trực tiếp |

**Chi tiết installer** (`FlashDevelop/Installer/Installer.nsi`):
- Version hiện tại: `5.3.4` (dòng `!define VERSION`)
- Cài toàn bộ `FlashDevelop\Bin\Debug\*` (trừ `.svn`, `.empty`, `*.db`, `*.pdb`...)
- `Uninstall.exe` được tạo lúc cài (`WriteUninstaller`), không cần có sẵn trong `Bin\Debug`
- Kiểm tra .NET 4.8 + Flash Player khi cài

### Smoke-test sau khi build

1. Chạy `FlashDevelop\Bin\Debug\FlashDevelop64.exe` — app mở, không crash.
2. Mở một project mẫu (ví dụ trong `Bin\Debug\Projects\`) — project load, tree view hiện đúng.
3. Bấm **F8** (Build Project) — status bar phải hiện "Build Started" rồi "Build Succeeded/Failed"
   (cần cấu hình Flex SDK trong Project Settings).
4. Test plugin mới: menu **Refactor → "Format documents in batch..."** (plugin `CodeFormatterBatch`
   tại `External/Plugins/CodeFormatterBatch/` — format hàng loạt chạy nền, có progress + cancel).

### Xử lý sự cố thường gặp

| Lỗi | Nguyên nhân | Cách sửa |
|-----|-------------|----------|
| `makensis` không nhận diện | Chưa cài NSIS / chưa vào PATH | Cài NSIS, dùng đường dẫn đầy đủ `C:\Program Files (x86)\NSIS\makensis.exe` |
| Build lỗi `CS0246` thiếu type | Thiếu .NET 4.8 SDK | Cài .NET Framework 4.8 Developer Pack |
| App chạy nhưng thiếu plugin | Plugin chưa build / chưa copy vào `Bin\Debug\Plugins` | Build solution đầy đủ (mọi plugin project trong `External/Plugins`) |
| `No localized string found: ...` khi mở app | Vấn đề resource embedding có sẵn của repo | Không ảnh hưởng chức năng chính; cần sửa riêng nếu muốn hết cảnh báo |
| F8 chỉ hiện "Build Started" rồi đứng | `fdbuild.exe` chưa chạy được (thiếu Flex SDK / sai cấu hình project) | Kiểm tra `Tools\fdbuild\fdbuild.exe` tồn tại + cấu hình SDK trong project |

### Cấu trúc repo liên quan

```
FlashDevelop.sln                 — solution chính (app + PluginCore + ~35 plugin)
FlashDevelop/                    — ứng dụng chính (WinForms, net48)
  Bin/Debug/                     — đầu ra build + nơi chạy standalone
  Properties/Program.manifest    — DPI PerMonitorV2 (đã nâng cấp)
PluginCore/                      — core library + ScintillaNet + DockPanelSuite
External/Plugins/                — các plugin (CodeFormatter, CodeFormatterBatch, ...)
External/Plugins/CodeFormatterBatch/ — plugin format code hàng loạt (mới)
External/Themes/                 — theme nguồn (DefaultTheme)
FlashDevelop/Installer/          — Installer.nsi + Binary/ (sản phẩm đóng gói)
CI/build.cmd                     — quy trình build + đóng gói chính thức của CI
Releases/                        — các bản release chính thức (5.3.3, ...)
```

Góp ý
--------

* Đọc ghi chú đóng góp từ [tệp CONTRIBUTING.md.](https://github.com/fdorg/flashdevelop/blob/development/CONTRIBUTING.md)