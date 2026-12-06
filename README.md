# Nexa Island

<p align="center"><img src="NexaIsland/Assets/nexa-logo.svg" alt="Nexa Island" width="420" /></p>

Dynamic Island gọn nhẹ cho Windows 10 (build 19041 trở lên) và Windows 11, viết bằng WPF/.NET 10. Bản source này là **nhánh phát triển 0.10.1**, chưa được chứng nhận là bản 1.0 hoàn thiện; các hạng mục QA trên Windows thật vẫn cần thực hiện.

## Tải bản chạy thử

Sau khi source được đưa lên GitHub:

1. Mở tab **Actions** và chọn workflow **Build Nexa Island (Windows x64)**.
2. Chạy **Run workflow** hoặc push lên `main`/`master`.
3. Chờ cả `Core tests` và `Windows build` hoàn tất.
4. Tải **một** artifact phù hợp với nhu cầu:
   - `NexaIsland-portable-win-x64`: ZIP portable và SHA256.
   - `NexaIsland-installer-win-x64`: bộ cài per-user và SHA256.
5. Chỉ cần tải một trong hai gói; không phải tải cả installer lẫn portable.

Artifact Actions không đính kèm thêm EXE độc lập vì EXE đã nằm trong ZIP và installer. Khi push tag `vX.Y.Z`, workflow tái tạo EXE byte-for-byte từ ZIP đã xác minh, kiểm tra SHA256 rồi tạo GitHub Release đầy đủ với EXE, ZIP, installer và `SHA256SUMS.txt`. Ví dụ:

```bash
git tag v0.9.1
git push origin v0.9.1
```

Không cần cài .NET Runtime trên máy người dùng vì bản phát hành vẫn là self-contained single-file `win-x64`. Chưa bật ký mã; Windows SmartScreen có thể cảnh báo với ứng dụng chưa ký.

## Tính năng hiện tại

- Pill nổi trên desktop, mở rộng/thu gọn bằng hover-intent, giữ trang vừa mở gần nhất.
- Nhận diện Nexa Island mới: logo island/sun, Windows ICO đa kích thước, biểu tượng vector và bảng màu graphite / ivory / terracotta / sage.
- Giao diện WPF đã chuẩn hóa token màu, typography Segoe UI, phân cấp navigation và trạng thái chọn; nút có hover/pressed/disabled và viền focus bàn phím rõ ràng.
- Chống chạy nhiều instance; lần chạy tiếp theo kích hoạt cửa sổ đang mở.
- Phát hiện fullscreen theo Windows notification-state và fallback kích thước cửa sổ; logic quyết định có unit test.
- Tùy chọn chạy cùng Windows bằng tham số `--startup`, ẩn trước khi khởi tạo media và không chủ động chiếm focus khi khởi động.
- Media Session theo sự kiện; thời lượng phát được ngoại suy từ timeline và playback rate; thanh tiến trình cập nhật khi trang Nhạc đang mở.
- Điều khiển âm lượng endpoint đầu ra Windows qua Core Audio; không cần driver hoặc package bổ sung.
- Lời bài hát lấy từ LRCLIB; xử lý 404 như không tìm thấy, fallback `/api/search`, parser LRC hỗ trợ offset và nhiều timestamp.
- Focus/Pomodoro lưu deadline UTC, tạm dừng/tiếp tục và khôi phục phiên sau khi mở lại ứng dụng; bộ đếm UI chỉ chạy mỗi giây khi trang Focus đang hiển thị.
- Water có hoàn tác lần ghi gần nhất và tổng hợp 7 ngày.
- Tasks có lọc trạng thái, sửa công việc và nhập nhanh `#today`, `#tomorrow`, `#yyyy-MM-dd`, `@HH:mm`.
- File Shelf ghim file/thư mục; kiểm tra và mở đường dẫn chạy ngoài UI thread để tránh treo khi UNC chậm.
- Settings có chọn màn hình hiển thị và truy vấn DPI theo màn hình đích.
- Trang Hệ thống điều khiển âm lượng thiết bị đầu ra mặc định qua Core Audio: thanh trượt, tăng/giảm 5% và bật/tắt tiếng.
- Media refresh burst được gộp; position-only event không buộc WPF layout lại; lyric cache được giới hạn 64 mục.
- Cấu hình cục bộ; ghi JSON nguyên tử, giữ `.bak`, thử khôi phục khi file chính hỏng.
- Log xoay vòng tại `%LOCALAPPDATA%\NexaIsland\logs`.
- WinGlass: chọn Acrylic, Mica hoặc tắt hiệu ứng; native DWM backdrop trên Windows 11 build 22621+, nền bán trong suốt thay thế khi không được hỗ trợ.
- CI chạy unit test Core trên Ubuntu, build/publish và smoke test EXE trên Windows runner, tạo ZIP/checksum/installer.

## Build trên Windows

Yêu cầu theo đặc tả hiện tại: Windows 10 build 19041 trở lên, .NET 10 SDK và (nếu muốn tạo installer thủ công) Inno Setup 6. **Vòng đời runtime:** .NET 8 đã hết hỗ trợ ngày 10/11/2026; ứng dụng đã chuyển sang .NET 10 LTS, được hỗ trợ đến 14/11/2028. Cần cài các bản vá .NET 10 mới nhất trong suốt vòng đời hỗ trợ. [Chính sách hỗ trợ Microsoft](https://dotnet.microsoft.com/en-us/platform/support/policy).

```powershell
Set-ExecutionPolicy -Scope Process Bypass
.\NexaIsland\build-windows.ps1
```

EXE: `NexaIsland/publish/NexaIsland.exe`.

Hệ thống nhận diện: xem `NexaIsland/Assets/nexa-logo.svg`, `NexaIsland/Assets/nexa-mark.svg` và `docs/brand-guidelines.md`. Design tokens nằm trong `App.xaml` và `design-system/nexaisland/MASTER.md`.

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

Đây chưa phải bản 1.0. Các hạng mục còn lại gồm: tách module/ViewModel và domain services khỏi MainWindow, tách settings/data và migration đầy đủ, UI vi/en và theme tuỳ chọn đầy đủ, shell icon và UNC cancellation cho File Shelf, Windows toast/quiet hours, recurrence và thống kê Focus/Water, coverage reporting, ký mã, QA DPI nhiều màn hình và kiểm tra cài/nâng cấp/gỡ trên Windows 10/11 thật. Xem `docs/UPGRADE-STATUS.md`, `docs/DECISIONS.md`, `docs/performance.md` và `docs/manual-test-checklist.md`.

CI chạy Core tests, Windows self-contained publish, format verification, startup/single-instance smoke test, Inno Setup, ZIP/checksum và upload hai artifact độc lập để người dùng chỉ tải định dạng mình cần. Các bước này không thay thế QA tương tác, đo CPU/RAM hoặc kiểm tra DWM trên Windows thật; xem tab Actions và `docs/manual-test-checklist.md`.
