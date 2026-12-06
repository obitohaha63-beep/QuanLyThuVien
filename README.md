# Hệ thống quản lý thư viện

Đồ án dùng C# 13 / .NET 9, ASP.NET Core MVC và Razor cho Website bạn đọc, Windows Forms cho ứng dụng quản trị, EF Core 9 và Microsoft SQL Server. Website và desktop dùng cùng dữ liệu và dịch vụ nghiệp vụ trong `Library.Server`.

## Chạy đồ án

### Cần có

- Windows và .NET SDK 9.
- SQL Server Express instance `SQLEXPRESS` (hoặc cập nhật chuỗi kết nối trong `src/Library.Server/appsettings.json` / `appsettings.Local.json`).
- Mở PowerShell tại thư mục chứa `ThuVien.sln` (thư mục solution sau khi giải nén).

### Chạy cả Website và desktop

```powershell
./scripts/Start-Poc.ps1
```

Script build solution, khởi động server ở `http://localhost:5080` rồi mở ứng dụng Windows Forms. Server tự chạy các migration còn thiếu và tạo dữ liệu demo; migration mới chỉ bổ sung cấu trúc/dữ liệu, không xóa cơ sở dữ liệu.

### Tạo cơ sở dữ liệu khi nộp bài

Thư mục `scripts/database` chứa script SQL tạo cơ sở dữ liệu và toàn bộ cấu trúc theo EF Core migrations hiện tại. Trong SQL Server Management Studio, kết nối tới đúng instance SQL Server (mặc định là `localhost\SQLEXPRESS`), mở và chạy `scripts/database/CreateDatabase.sql`. Script tạo database `LibraryUniversityPoc20261023` nếu chưa có và áp dụng các migration còn thiếu; script không xóa database đang tồn tại.

Sau đó chạy `./scripts/Start-Poc.ps1`. Server tự tạo các role, tài khoản demo, chính sách ban đầu và dữ liệu mẫu qua `SeedData.InitializeAsync`. Nếu dùng tên database hoặc SQL Server instance khác, hãy cập nhật connection string trong `src/Library.Server/appsettings.json` hoặc `appsettings.Local.json` cho khớp với database script. Khi thêm migration mới, chạy `./scripts/database/Generate-DatabaseScript.ps1` để cập nhật file SQL nộp kèm.

Chỉ mở Website/API:

```powershell
./scripts/Start-Poc.ps1 -WebOnly
```

Sau khi đã build có thể dùng `-SkipBuild`. Có thể chạy thủ công trong hai cửa sổ PowerShell:

```powershell
dotnet run --project src/Library.Server --launch-profile http
dotnet run --project src/Library.Desktop
```

Nếu SQL Server Express đang dừng, mở PowerShell bằng quyền quản trị viên và chạy:

```powershell
Start-Service -Name 'MSSQL$SQLEXPRESS'
```

Trang Web: `http://localhost:5080`. API health check: `http://localhost:5080/health`. OpenAPI: `http://localhost:5080/openapi/v1.json`.

## Tài khoản demo

Mật khẩu chung: **Library@123**. Chỉ dùng các tài khoản này cho môi trường demo cục bộ.

| Tài khoản | Vai trò | Đăng nhập ở |
|---|---|---|
| `manager` | Quản trị viên | Windows Forms |
| `librarian` | Thủ thư | Windows Forms |
| `SV001` | Độc giả | Website |
| `SV002` | Độc giả | Website |

Hai tài khoản demo bạn đọc có thẻ và phí năm đã thanh toán để có thể chạy kịch bản ngay. Tài khoản mới đăng ký trên Website cần Thủ thư tạo khoản phí và ghi nhận thanh toán tại quầy trước khi gửi yêu cầu mượn, đặt trước hoặc gia hạn.

## Luồng thao tác theo vai trò

### Khách truy cập

1. Mở trang **Khám phá sách** để tìm theo tên, tác giả hoặc ISBN.
2. Lọc theo thể loại, nhà xuất bản, năm và tình trạng còn sách; sắp xếp theo tên, năm hoặc lượt mượn.
3. Chọn đầu sách để xem chi tiết, số bản, vị trí kệ và đánh giá.
4. Chọn **Đăng ký**, nhập họ tên, email, điện thoại và mật khẩu. Email là tên đăng nhập.

### Độc giả trên Website

1. Đăng nhập bằng email/tài khoản và mật khẩu. Menu có **Giao dịch của tôi** và **Tài khoản**.
2. Trong **Tài khoản**, cập nhật thông tin cá nhân, đổi mật khẩu, xem mã/hạn thẻ, phí sử dụng theo năm và các khoản phạt.
3. Với sách còn bản, mở chi tiết và chọn **Gửi yêu cầu mượn**. Hệ thống giữ tạm một bản sao và ghi hạn đến nhận trong **Giao dịch của tôi**. Yêu cầu Web chưa phải phiếu mượn chính thức.
4. Với sách hết bản, chọn **Đặt trước**. Có thể hủy yêu cầu khi còn ở trạng thái chờ hoặc sẵn sàng.
5. Khi Thủ thư xác nhận đã giao sách, phiếu mượn chính thức xuất hiện trong lịch sử. Độc giả có thể chọn **Gia hạn** nếu thẻ/phí hợp lệ, không có nợ phạt hoặc người khác đang chờ sách và chưa quá hạn/số lần cho phép.
6. Sau khi đã mượn, độc giả có thể chấm sao và bình luận ở trang chi tiết sách; mỗi người có một đánh giá cho mỗi đầu sách.

### Thủ thư trên Windows Forms

Đăng nhập bằng `librarian`. Server kiểm tra mật khẩu, trạng thái tài khoản và vai trò trước mọi API quản trị. Vai trò Thủ thư không nhìn thấy tab **Danh mục** và **Chính sách**.

- **Mượn / Trả**: lập phiếu tại quầy theo mã bạn đọc và mã bản sao; khi nhận trả, chọn tình trạng tốt, hư hỏng hoặc thất lạc. Hệ thống cập nhật bản sao và tự tạo khoản phạt theo chính sách hiện hành.
- **Đầu sách**: tìm, thêm, sửa, ẩn hoặc xóa cứng đầu sách chưa có bản sao/lịch sử; gán nhiều tác giả và thể loại, nhà xuất bản, số trang, ngôn ngữ và ảnh bìa.
- **Bản sao**: tìm, thêm, sửa vị trí và trạng thái. Để trống mã khi tạo mới để server sinh mã vạch. Không thể xóa bản sao đã được mượn/giữ hoặc có lịch sử.
- **Tài khoản**: tìm và cập nhật hồ sơ bạn đọc; Manager còn quản lý nhân viên, vai trò và đặt lại mật khẩu.
- **Độc giả / Phí / Báo cáo**: cập nhật hồ sơ, khóa/mở thẻ, tạo khoản phí năm và ghi nhận thanh toán đủ; xem/thu phí, tiền phạt, danh sách yêu cầu mượn Web, đặt trước, tổng quan, lượt mượn theo tháng, sách/độc giả mượn nhiều, quá hạn và xuất CSV.
- **Lịch sử / Quá hạn**: lọc theo trạng thái, quá hạn, ngày; tìm theo tên/mã độc giả, mã phiếu, mã bản sao hoặc tên sách; chọn phiếu đang mượn để gia hạn tại quầy.
- **Đăng xuất**: đóng phiên desktop. Mở lại ứng dụng để đăng nhập bằng tài khoản khác.

Để xác nhận yêu cầu mượn Web: mở tab **Yêu cầu mượn Web** trong mục **Độc giả / Phí / Báo cáo**, chọn yêu cầu còn hạn rồi bấm **Xác nhận giao sách / lập phiếu**. Để xử lý đặt trước, mở tab **Đặt trước**; giữ sách cho yêu cầu chờ, xác nhận lấy để lập phiếu hoặc hủy theo yêu cầu bạn đọc.

### Quản trị viên

Đăng nhập bằng `manager`. Ngoài các màn hình của Thủ thư, Manager có:

- **Danh mục**: thêm/sửa/xóa tác giả, thể loại và nhà xuất bản. Không xóa mục đang được sách sử dụng.
- **Chính sách**: đặt giới hạn sách, số ngày mượn/gia hạn, số lần gia hạn, thời gian giữ sách, thời hạn thẻ, phí thẻ năm, hạn mức đặt trước và mức phạt. Mỗi lần lưu tạo một phiên bản mới; dữ liệu giao dịch cũ được giữ nguyên.
- **Tài khoản**: tạo/cập nhật/khóa nhân viên, gán vai trò và đặt lại mật khẩu. Hệ thống không cho tự khóa/hạ quyền Manager đang đăng nhập và luôn giữ lại ít nhất một Manager.

## Nghiệp vụ và dữ liệu

- Web và desktop gọi chung quy tắc kiểm tra bạn đọc, hạn mức, thẻ, phí, tiền phạt và tình trạng bản sao.
- Mượn/trả, giữ bản sao và xử lý hàng chờ chạy trong transaction SQL Server có khóa nghiệp vụ để tránh cho mượn trùng.
- Mật khẩu được băm bằng ASP.NET Core Identity; Website dùng cookie HttpOnly và antiforgery, desktop dùng bearer token. Reader chỉ xem dữ liệu của chính mình; role/Active được đọc lại theo từng request.
- Phí thẻ theo năm được lưu riêng với tiền phạt. Tiền phạt trễ hạn, hư hỏng hoặc thất lạc lấy mức hiện hành; khoản đã tạo không tự tính lại khi đổi chính sách.
- Ảnh sách lưu dưới `src/Library.Server/wwwroot/images/books`. API chỉ nhận ảnh đã upload; dữ liệu sách lưu đường dẫn tương đối.

## Cấu trúc mã nguồn

Toàn bộ solution, mã nguồn, tài liệu, kiểm thử và script chạy/cơ sở dữ liệu nằm trong cùng thư mục gốc chứa `ThuVien.sln`.

| Thư mục | Trách nhiệm |
|---|---|
| `src/Library.Core` | Entity, DTO, validation và quy tắc thuần |
| `src/Library.Server/Controllers` | MVC cho Website và API cho hai ứng dụng |
| `src/Library.Server/Services` | Nghiệp vụ danh mục, lưu thông, tài khoản, phí, phạt, đặt trước và báo cáo |
| `src/Library.Server/Data` | EF Core, Identity, seed và migration |
| `src/Library.Server/Views` | Razor view cho Khách và Độc giả |
| `src/Library.Desktop/Controls` | Màn hình WinForms và xử lý sự kiện |
| `src/Library.Desktop/Services` | API client dùng chung cho WinForms |

Mỗi hàm nghiệp vụ và event handler mới có chú thích ngắn để sinh viên có thể lần theo giao diện → controller/API → service → cơ sở dữ liệu. Hướng dẫn Visual Studio Designer hiện có ở [docs/DESIGNER-GUIDE.md](docs/DESIGNER-GUIDE.md).

## Build

```powershell
dotnet build ThuVien.sln
```

Migration được áp dụng tự động khi server khởi động. Có thể xem danh sách migration ở `src/Library.Server/Data/Migrations`.
