# Cây thư mục source chính

Danh sách này phản ánh source hiện hành sau khi tách lớp theo PRD PDF. Các migration và tài nguyên tĩnh được lược bớt để dễ đọc.

```text
src/
├── Library.Core/
│   ├── Domain/                         # Mỗi entity nghiệp vụ một file
│   │   ├── Reader.cs
│   │   ├── Staff.cs
│   │   ├── Book.cs
│   │   ├── BookCopy.cs
│   │   ├── Loan.cs
│   │   ├── LoanItem.cs
│   │   ├── ReaderFee.cs
│   │   ├── Fine.cs
│   │   ├── Reservation.cs
│   │   ├── Review.cs
│   │   └── BorrowRequest.cs
│   ├── Contracts.cs                    # DTO, request và response dùng chung
│   ├── PrdContracts.cs                 # ViewModel/contract theo sơ đồ PRD
│   └── Library.Core.csproj
├── Library.Desktop/
│   ├── Controls/
│   │   ├── UcStaffManagement.cs
│   │   ├── UcBookManagement.cs
│   │   ├── UcCopyManagement.cs
│   │   ├── UcReaderManagement.cs
│   │   ├── UcFeeManagement.cs
│   │   ├── UcFineManagement.cs
│   │   ├── UcPolicyManagement.cs
│   │   ├── UcBorrowing.cs
│   │   ├── UcReturn.cs
│   │   ├── UcReservationManagement.cs
│   │   ├── UcLoanHistory.cs
│   │   ├── UcStatistics.cs
│   │   └── MetadataControl.cs
│   ├── Services/
│   │   ├── ApiClientBase.cs
│   │   ├── LibraryApiClient.cs
│   │   ├── BookApiClient.cs
│   │   ├── BorrowApiClient.cs
│   │   ├── FeeApiClient.cs
│   │   └── ReportApiClient.cs
│   ├── FrmLogin.cs
│   ├── FrmMain.cs
│   └── Program.cs
└── Library.Server/
    ├── Controllers/                    # Mỗi MVC/API controller một file
    │   ├── AccountController.cs
    │   ├── CatalogController.cs
    │   ├── BorrowController.cs
    │   ├── ReaderController.cs
    │   ├── BorrowsApiController.cs
    │   ├── BooksApiController.cs
    │   ├── FeesApiController.cs
    │   ├── FinesApiController.cs
    │   ├── ReservationsApiController.cs
    │   ├── ReportsApiController.cs
    │   └── ...
    ├── Data/
    │   ├── LibraryDbContext.cs
    │   ├── SeedData.cs
    │   └── Migrations/
    ├── Services/                       # Mỗi service nghiệp vụ một file
    │   ├── AuthService.cs
    │   ├── StaffService.cs
    │   ├── BookService.cs
    │   ├── BorrowService.cs
    │   ├── ReaderService.cs
    │   ├── FeeService.cs
    │   ├── FineService.cs
    │   ├── ReservationService.cs
    │   ├── ReviewService.cs
    │   ├── PolicyService.cs
    │   ├── AdministrationService.cs
    │   ├── CopyService.cs
    │   └── ReportService.cs
    └── Views/                           # Razor Web cho Guest / Reader
```

`Library.Desktop` là ứng dụng Windows Forms quản trị, gọi `Library.Server` qua Web API. `Library.Server` cung cấp Razor Web và API. `Library.Core` chứa entity, DTO và contract dùng chung. Hợp đồng chi tiết và đường truy vết từng sơ đồ nằm trong `PRD-TRACEABILITY.md` và `TruyVet_20_SequenceDiagram_theo_4_Folder.md`.    
