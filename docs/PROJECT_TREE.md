# Cấu trúc solution hiện tại

Toàn bộ source, script cơ sở dữ liệu, kiểm thử và tài liệu nằm dưới thư mục gốc `thu_vien`, cùng cấp với `ThuVien.sln`.

```text
thu_vien/
├── ThuVien.sln
├── src/
│   ├── Library.Core/             # Entity miền và DTO/ViewModel dùng chung
│   ├── Library.Server/           # ASP.NET Core MVC, Razor, Web API, EF Core
│   └── Library.Desktop/          # Ứng dụng quản trị Windows Forms
├── tests/
│   ├── Library.Tests/            # xUnit cho service, Web/API và SQL Server
│   ├── Library.Desktop.Tests/    # xUnit cho giao diện WinForms trên Windows
│   └── Library.Desktop.Smoke/    # Công cụ chụp giao diện, không phải test suite
├── scripts/
│   ├── Start-Poc.ps1             # Build, khởi động Server rồi mở Desktop
│   ├── Test-Poc.ps1              # Chạy hai project xUnit
│   └── database/
│       ├── CreateDatabase.sql    # Tạo database rỗng
│       └── Generate-DatabaseScript.ps1
├── docs/
├── artifacts/                    # Log khởi chạy và kết quả test
├── Directory.Build.props
├── global.json
└── README.md
```

## Các project trong `src`

```text
src/Library.Core/
├── Domain/                       # Reader, Staff, Book, BookCopy, Loan, Fine, …
├── Contracts.cs                 # DTO/request/response dùng qua các tầng
├── PrdContracts.cs              # Các ViewModel/contract bổ sung
└── Library.Core.csproj

src/Library.Server/
├── Controllers/                 # MVC controllers và API controllers
├── Data/                        # LibraryDbContext, SeedData, Migrations
├── Services/                    # Nghiệp vụ và các interface service
├── Views/                       # Razor Views cho cổng độc giả
├── wwwroot/                     # CSS, thư viện tĩnh và ảnh bìa
├── Program.cs
└── Library.Server.csproj

src/Library.Desktop/
├── Controls/                    # 12 màn nghiệp vụ + MetadataControl
├── Services/                    # ApiClientBase, LibraryApiClient và typed clients
├── FrmLogin.cs
├── FrmMain.cs
├── Program.cs
└── Library.Desktop.csproj
```

Các tên file thực tế, kể cả controller và API client, có thể xem trực tiếp trong ba thư mục trên. Một số màn WinForms được thiết kế bằng `.Designer.cs`; các màn còn lại dựng control trực tiếp trong file `.cs`.

## Luồng ứng dụng

- `Library.Server` phục vụ website Razor và API. Website dùng cookie authentication; API xác thực nhân viên bằng bearer token.
- `Library.Desktop` là ứng dụng WinForms dành cho nhân viên thư viện (Librarian/Manager). Người đọc dùng cổng Web. Mọi yêu cầu dữ liệu từ Desktop đi qua client trong `Services`.
- Nghiệp vụ server được chia theo service; truy cập dữ liệu qua `LibraryDbContext` và EF Core.
- Server tự áp dụng EF Core migrations và nạp dữ liệu khởi tạo tại startup qua `Data/SeedData.cs`.
- Script tạo database để nộp cùng đồ án nằm ở `scripts/database/`; lệnh chạy và yêu cầu SQL Server ghi trong `README.md`.

## Tài liệu đối chiếu source

- [PRD-TRACEABILITY.md](PRD-TRACEABILITY.md): ánh xạ các luồng nghiệp vụ với class, method và route hiện hành.
- [UI-MAPPING-3.9.md](UI-MAPPING-3.9.md): trang Web và màn Desktop cùng các điểm vào xử lý.
- [DESIGNER-GUIDE.md](DESIGNER-GUIDE.md): cách tìm và mở màn hình WinForms.
- [TESTING.md](TESTING.md): lệnh và điều kiện chạy bộ xUnit.
- [PhanCong_File_src_4_ThanhVien.md](PhanCong_File_src_4_ThanhVien.md): phân công file source theo thành viên.
