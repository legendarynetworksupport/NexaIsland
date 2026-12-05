# Nexa Island

Dynamic Island gọn nhẹ cho Windows 10 (build 19041 trở lên) và Windows 11, viết bằng WPF/.NET 10. Bản source này là **nền tảng nâng cấp 0.4.0**, chưa được chứng nhận là bản 1.0 hoàn thiện; các hạng mục QA trên Windows thật vẫn cần thực hiện.

## Tải bản chạy thử

Sau khi source được đưa lên GitHub:

1. Mở tab **Actions** và chọn workflow **Build Nexa Island (Windows x64)**.
2. Chạy **Run workflow** hoặc push lên `main`/`master`.
3. Chờ cả hai job `Core tests` và `Windows build` hoàn tất.
4. Mở run thành công, tải artifact **NexaIsland-win-x64**.
5. Giải nén `NexaIsland-win-x64.zip` để dùng bản portable, hoặc chạy `NexaIsland-Setup-*.exe` để cài theo người dùng.

Khi push tag có dạng `vX.Y.Z`, workflow tạo GitHub Release với EXE, ZIP portable, installer và `SHA256SUMS.txt`. Ví dụ:

```bash
git tag v0.3.0
git push origin v0.3.0
```

Không cần cài .NET Runtime trên máy người dùng vì bản phát hành là self-contained single-file `win-x64`. Chưa bật ký mã; Windows SmartScreen có thể cảnh báo với ứng dụng chưa ký.

## Tính năng hiện tại

- Pill nổi trên desktop, mở rộng/thu gọn bằng hover-intent, giữ trang vừa mở gần nhất.
- Chống chạy nhiều instance; lần chạy tiếp theo kích hoạt cửa sổ đang mở.
- Phát hiện fullscreen theo Windows notification-state và fallback kích thước cửa sổ; logic quyết định có unit test.
- Tùy chọn chạy cùng Windows bằng tham số `--startup`, ẩn trước khi khởi tạo media và không chủ động chiếm focus khi khởi động.
- Media Session theo sự kiện; thời lượng phát được ngoại suy từ timeline và playback rate; thanh tiến trình cập nhật khi trang Nhạc đang mở.
- Lời bài hát lấy từ LRCLIB; xử lý 404 như không tìm thấy, fallback `/api/search`, parser LRC hỗ trợ offset và nhiều timestamp.
- Tập trung Pomodoro cơ bản, theo dõi nước, công việc đến hạn, File Shelf và trang hệ thống.
- Cấu hình cục bộ; ghi JSON nguyên tử, giữ `.bak`, thử khôi phục khi file chính hỏng.
- Log xoay vòng tại `%LOCALAPPDATA%\NexaIsland\logs`.
- WinGlass: chọn Acrylic, Mica hoặc tắt hiệu ứng; native DWM backdrop trên Windows 11 build 22621+, nền bán trong suốt thay thế khi không được hỗ trợ.
- CI chạy unit test Core trên Ubuntu, build/publish và smoke test EXE trên Windows runner, tạo ZIP/checksum/installer.

## Build trên Windows

Yêu cầu theo đặc tả hiện tại: Windows 10 build 19041 trở lên, .NET 10 SDK và (nếu muốn tạo installer thủ công) Inno Setup 6. **Lưu ý:** Microsoft đã kết thúc hỗ trợ .NET 10 vào ngày 10/11/2026; bản này vẫn giữ .NET 10 để tuân thủ prompt gốc, nhưng cần một đợt nâng cấp framework riêng trước khi phát hành sản phẩm dài hạn.

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\NexaIsland\build-windows.ps1
```

EXE: `NexaIsland/publish/NexaIsland.exe`.

Chạy unit test Core:

```bash
dotnet test tests/NexaIsland.Core.Tests/NexaIsland.Core.Tests.csproj --configuration Release
```

## Cấu trúc source

- `NexaIsland/`: ứng dụng WPF/Windows.
- `NexaIsland.Core/`: logic thuần .NET 10, không phụ thuộc WPF/Windows.
- `tests/NexaIsland.Core.Tests/`: unit test cho Core.
- `.github/workflows/windows-build.yml`: CI và release pipeline.
- `installer/nexa.iss`: cấu hình Inno Setup.
- `docs/`: quyết định kỹ thuật, kiến trúc và checklist QA.

## Quyền riêng tư

Cấu hình, công việc, bản ghi nước và danh sách đường dẫn File Shelf được lưu cục bộ tại `%LOCALAPPDATA%\NexaIsland`. File Shelf chỉ lưu đường dẫn; ứng dụng không sao chép hoặc upload file gốc. Khi người dùng bấm tải lời bài hát, tên bài, nghệ sĩ, album và thời lượng (nếu có) được gửi qua HTTPS tới `lrclib.net`. Workflow không tạo tài khoản, không quảng cáo và không telemetry.

## Giới hạn và QA còn lại

Đây chưa phải bản 1.0. Các hạng mục lớn còn thiếu gồm: kiến trúc module/ViewModel đầy đủ, Focus có thể khôi phục sau restart, settings/data tách file và migration đầy đủ, UI cài đặt vi/en/theme hoàn chỉnh, Core Audio volume thực, icon thật cho File Shelf, toast notification, multi-monitor selector, coverage/installer QA và kiểm tra tương thích trên Windows 10/11 thật. Xem `docs/UPGRADE-STATUS.md`, `docs/DECISIONS.md` và `docs/manual-test-checklist.md`.

Môi trường biên tập trong phiên này không có .NET SDK hoặc Windows desktop. Tuy vậy, GitHub Actions run [#8](https://github.com/legendarynetworksupport/NexaIsland/actions/runs/47497304374) đã chạy thành công: 28 Core tests, Windows self-contained publish, format check, startup/single-instance smoke test, biên dịch Inno Setup và upload artifact. Giao diện WinGlass, DPI, tray, shutdown và quy trình cài/gỡ vẫn cần QA trực tiếp trên Windows.
