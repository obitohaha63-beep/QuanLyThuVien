# Build và kiểm thử tự động

## Chạy bộ xUnit

Mở PowerShell tại thư mục gốc solution (`thu_vien`) và chạy:

```powershell
./scripts/Test-Poc.ps1
```

Script chạy lần lượt hai project xUnit:

- `tests/Library.Tests/Library.Tests.csproj` kiểm tra nghiệp vụ và Web/API; một số kiểm thử cần SQL Server.
- `tests/Library.Desktop.Tests/Library.Desktop.Tests.csproj` kiểm tra các thành phần WinForms trên Windows.

Kết quả TRX được ghi ở `artifacts/TestResults/library-api-tests.trx` và `artifacts/TestResults/library-desktop-tests.trx`. Đầu ra biên dịch của lượt kiểm thử được chuyển vào thư mục tạm `%TEMP%\library-poc-xunit-build\` để hạn chế khóa DLL trong `src` khi server hoặc ứng dụng Desktop đang chạy.

Có thể chạy riêng từng project:

```powershell
dotnet test tests/Library.Tests/Library.Tests.csproj
dotnet test tests/Library.Desktop.Tests/Library.Desktop.Tests.csproj
```

## Yêu cầu môi trường

- Windows và .NET SDK 9; bộ test Desktop cần Windows để chạy WinForms.
- SQL Server Express đang chạy. Mặc định fixture sử dụng instance `SQLEXPRESS`.
- Nếu máy dùng instance khác, đặt `LIBRARY_TEST_SERVER` trước khi chạy:

```powershell
$env:LIBRARY_TEST_SERVER = '.\SQLEXPRESS'
./scripts/Test-Poc.ps1
```

Các kiểm thử tích hợp tạo database riêng có tiền tố `LibraryPoc_Test_` cùng mã định danh của lượt chạy. Fixture dọn database do chính fixture tạo khi kết thúc; không dùng database demo của ứng dụng làm database kiểm thử.

## Build và công cụ ảnh chụp

```powershell
dotnet build ThuVien.sln
```

`Library.Desktop.Smoke` là tiện ích chạy màn hình để chụp ảnh minh chứng, không phải project xUnit và không được `Test-Poc.ps1` gọi. Kết quả kiểm thử thay đổi theo source và môi trường máy; tài liệu này hướng dẫn cách chạy, không ghi sẵn số test pass của một lần chạy cũ.
