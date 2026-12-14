# Hệ thống Quản lý Thư viện

Đồ án môn **Ngôn ngữ lập trình C#** — Trường Đại học Sài Gòn  
Kiến trúc 3 tầng: **Web Portal (ASP.NET Core MVC 9)** + **Desktop Admin (Windows Forms .NET 9)** + **Backend API (ASP.NET Core Web API 9 + EF Core 9 + SQL Server)**

---

## 🚀 Chạy dự án

### Yêu cầu
- Windows + **.NET SDK 9.0**
- SQL Server Express (`SQLEXPRESS`) — hoặc cập nhật connection string trong `src/Library.Server/appsettings.Local.json`

### Chạy tất cả (Website + Desktop)
```powershell
./scripts/Start-Poc.ps1
```
- Server chạy tại `http://localhost:5080` (Web API + Swagger + MVC)
- Desktop tự kết nối đến server qua HTTP/JSON + JWT
- Migration & seed data tự chạy khi server khởi động

### Chỉ chạy Website/API
```powershell
./scripts/Start-Poc.ps1 -WebOnly
# Hoặc thủ công:
dotnet run --project src/Library.Server --launch-profile http
```

### Tạo CSDL từ script (khi nộp bài)
```sql
-- Mở trong SSMS, chạy file:
scripts/database/CreateDatabase.sql
```
Sau đó chạy `./scripts/Start-Poc.ps1` để seed data.

---

## 🔐 Tài khoản Demo

| Tài khoản | Mật khẩu | Vai trò | Đăng nhập |
|-----------|----------|---------|-----------|
| `manager` | `Library@123` | Quản trị viên | Windows Forms |
| `librarian` | `Library@123` | Thủ thư | Windows Forms |
| `SV001` / `SV002` | `Library@123` | Độc giả | Website (http://localhost:5080) |

> Độc giả mới đăng ký trên Web cần Thủ thư tạo phí & thu phí tại quầy mới được mượn/đặt trước/gia hạn.

---

## 🎯 Luồng nghiệp vụ chính

| Vai trò | Chức năng nổi bật |
|---------|-------------------|
| **Khách** | Tra cứu sách, xem chi tiết, đăng ký tài khoản |
| **Độc giả (Web)** | Gửi yêu cầu mượn (giữ 72h), đặt trước FIFO, gia hạn online, xem phí/phạt, đánh giá sao |
| **Thủ thư (Desktop)** | Lập phiếu mượn/trả tại quầy, xác nhận yêu cầu Web, quản lý đầu sách/bản sao, thu phí thẻ, thu tiền phạt, duyệt đặt trước |
| **Manager (Desktop)** | Tất cả Thủ thư + Quản lý nhân viên/phân quyền, cấu hình PolicyVersion (phí, phạt, giới hạn), báo cáo thống kê xuất Excel/CSV |

---

## 🏗️ Kiến trúc & Cấu trúc Source

```
QuanLyThuVien/
├── src/
│   ├── Library.Core/              # Domain Entities, DTOs, Business Rules
│   │   └── Domain/                # Book, BookCopy, Reader, Loan, Reservation, ReaderFee, Fine, PolicyVersion, ...
│   ├── Library.Server/            # Backend (ASP.NET Core 9)
│   │   ├── Controllers/           # 18 Controllers (API + MVC)
│   │   ├── Services/              # 11 Business Services
│   │   ├── Data/                  # LibraryDbContext, 14 Migrations, SeedData
│   │   └── Views/                 # Razor Views (Web Portal)
│   └── Library.Desktop/           # Windows Forms Admin (.NET 9)
│       ├── Controls/              # 12 UserControls
│       └── Services/              # 9 Typed HttpClients
├── tests/                         # 57 Unit tests + 7 UI tests
├── docs/
│   ├── sequence_diagram.md        # 23 Sequence Diagrams (mô tả)
│   ├── sequence_sd_3_6_8.puml     # PlantUML SD 3.6.8 (đã sửa)
│   ├── sequence_sd_3_6_20b.puml   # PlantUML SD 3.6.20b (đã sửa)
│   └── TruyVet_20_SequenceDiagram_theo_4_Folder.md  # Traceability matrix
└── scripts/
    ├── Start-Poc.ps1              # Chạy toàn bộ
    └── database/                  # SQL scripts
```

---

## ✅ Trạng thái

| Kiểm tra | Kết quả |
|----------|---------|
| **Build** | `dotnet build` — 0 Errors, 0 Warnings |
| **Unit Tests** | 57/57 Passed |
| **UI Tests** | 7/7 Passed |
| **Target Framework** | .NET 9.0 (C# 13) |
| **Sequence Diagrams** | 23 diagrams — 2 đã sửa khớp 100% code (SD 3.6.8, 3.6.20b) |

---

## 📚 Tài liệu tham khảo

- `docs/sequence_diagram.md` — Mô tả chi tiết 23 Sequence Diagrams
- `docs/TruyVet_20_SequenceDiagram_theo_4_Folder.md` — Ma trận truy vết code ↔ diagram theo 4 folder thành viên
- `docs/sequence_sd_3_6_8.puml` / `sequence_sd_3_6_20b.puml` — PlantUML cho 2 diagram đã sửa
- `PRD-TRACEABILITY.md`, `UI-MAPPING-3.9.md` — Traceability & UI mapping

---

## 👥 Nhóm thực hiện

| MSSV | Họ tên | Phân công chính |
|------|--------|-----------------|
| 3124411276 | **Đinh Công Thành** | Trưởng nhóm; Kiến trúc 3 tầng, Web API, EF Core, Identity, lưu thông mượn/trả/phí, báo cáo |
| 3124411220 | **Trần Huỳnh Phát** | Use Case, ERD, Physical Schema, SQL Server, kiểm thử |
| 3124411016 | **Vũ Quốc Anh** | Windows Forms, 12 UserControls, Typed HttpClients, xuất Excel, Class Diagram |
| 3124411110 | **Nguyễn Minh Huy** | Web Portal (MVC, Razor, Bootstrap), 20 Sequence Diagrams, phân quyền test |

**Giảng viên hướng dẫn:** TS. Cao Thái Phương Thanh  
**Năm học:** 2026 — Khoa Công nghệ Thông tin, Trường Đại học Sài Gòn