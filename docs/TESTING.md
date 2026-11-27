# Build và kiểm thử tự động

## Chạy toàn bộ xUnit

Mở PowerShell tại thư mục dự án và chạy:

```powershell
./scripts/Test-Poc.ps1
```

Lệnh này chạy lần lượt cả hai dự án xUnit trong solution. Kết quả được lưu thành hai file riêng trong `artifacts/TestResults`: `library-api-tests.trx` và `library-desktop-tests.trx`. Các file biên dịch kiểm thử được đặt trong thư mục tạm của Windows để không khóa DLL của ứng dụng đang chạy. Có thể chạy toàn solution trực tiếp bằng .NET CLI:

```powershell
dotnet test ThuVien.sln
```

## Nội dung được kiểm tra

- Quy tắc thuần: điều kiện mượn, hạn trả và các giới hạn nghiệp vụ.
- API và Web với SQL Server: đăng ký/đăng nhập, vai trò, hồ sơ độc giả, danh mục, đầu sách, bản sao, thẻ và phí năm, mượn/trả, gia hạn, hàng chờ đặt trước, tiền phạt, đánh giá, báo cáo, phân trang, kiểm tra lỗi và giao dịch đồng thời.
- WinForms trên luồng STA: khởi tạo và vẽ các màn hình, xác thực dữ liệu đăng nhập, kiểm tra các editor và thao tác đăng nhập thật, tải đầu sách vào danh sách chọn bản sao rồi tạo bản sao qua giao diện.

## Điều kiện chạy

- Windows và .NET SDK 9. Bộ kiểm thử giao diện WinForms cần Windows.
- SQL Server Express cục bộ với instance mặc định `SQLEXPRESS`.
- Nếu SQL Server dùng instance khác, đặt biến môi trường `LIBRARY_TEST_SERVER`, ví dụ:

```powershell
$env:LIBRARY_TEST_SERVER = '.\SQLEXPRESS'
./scripts/Test-Poc.ps1
```

Bộ test tạo cơ sở dữ liệu riêng với tiền tố `LibraryPoc_Test_` và mã GUID. Khi kết thúc, fixture chỉ xóa đúng cơ sở dữ liệu kiểm thử do chính lượt chạy đó tạo; cơ sở dữ liệu demo không bị thay đổi.

## Build riêng

```powershell
dotnet build ThuVien.sln
```

Dự án `Library.Desktop.Smoke` còn được giữ để tạo ảnh chụp màn hình khi cần làm minh chứng. Nó không phải bước kiểm thử bắt buộc; các kiểm tra giao diện thuộc bộ xUnit `Library.Desktop.Tests`.
