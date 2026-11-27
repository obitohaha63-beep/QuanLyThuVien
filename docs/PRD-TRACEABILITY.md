# Đối chiếu mã nguồn với PRD

Nguồn yêu cầu: bản PDF `BaoCao_QuanLyThuVien_CSharp_nhom_12.pdf` do nhóm cung cấp. Đây là tài liệu chuẩn; mã nguồn được tổ chức để có thể tìm lớp và hàm theo sơ đồ lớp, sơ đồ tuần tự ở Mục 3.3. Công nghệ vẫn là C# / .NET 9, ASP.NET Core MVC + Razor, Web API, Windows Forms, Identity, EF Core và SQL Server.

## Truy vết 20 sơ đồ tuần tự

| Sơ đồ | Tác nhân / giao diện | Trình tự lớp và hàm trong mã nguồn |
|---|---|---|
| 3.3.1 Đăng ký độc giả | Khách · Web | `AccountController.RegisterAsync(RegisterVm)` → `AuthService.RegisterReaderAsync(RegisterVm)` → `ReaderService.RegisterAsync(RegisterRequest)` → `LibraryDbContext.EmailExistsAsync` → tạo tài khoản Identity, role Reader và `Reader` → `SaveChangesAsync`. |
| 3.3.2 Đăng nhập / đăng xuất | Độc giả · Web; nhân viên · Desktop | Web: `AccountController.LoginAsync(LoginVm)` → `AuthService.AuthenticateAsync(string,string)` → kiểm tra Identity → controller phát hành cookie. Desktop: `FrmLogin.btnLogin_Click` → `LibraryApiClient.LoginAsync` → `AuthApiController.LoginAsync` → cùng `AuthService` → cấp bearer token; `FrmMain.ApplyRolePermissions(string)` áp dụng quyền màn hình. |
| 3.3.3 Hồ sơ cá nhân | Độc giả · Web | `AccountController.ProfileAsync` → `ReaderService.GetReaderProfileAsync(Guid)`; cập nhật: `AccountController.UpdateProfileAsync(ProfileVm)` → `ReaderService.UpdateReaderProfileAsync(Guid,ProfileVm)` → `Reader.UpdateProfile` → lưu. |
| 3.3.4 Nhân viên và phân quyền | Quản lý · Desktop | `UcStaffManagement` → `LibraryApiClient` → `StaffApiController` → `StaffService.CreateStaffAsync(StaffVm)` / `AssignRoleAsync(string,string)` → `AdministrationService` và Identity. Endpoint quản trị yêu cầu role Manager. |
| 3.3.5 Quản lý đầu sách | Thủ thư / Quản lý · Desktop | `UcBookManagement` → `BookApiClient` → `BooksApiController` → `BookService.AddBookAsync(BookVm)` / `UpdateBookAsync(int,BookVm)` → `Book.CreateFrom` → lưu. Biên mục dùng `MetadataControl` và `MetadataApiController`. |
| 3.3.6 Tra cứu sách | Khách / Độc giả · Web; nhân viên · Desktop | Web: `CatalogController.IndexAsync(BookSearchVm)` → `BookService.SearchBooksAsync(BookSearchVm)` → `LibraryDbContext.SearchBooksAsync`. Desktop: `UcBookManagement` → `BookApiClient` → `BooksApiController`. |
| 3.3.7 Quản lý bản sao | Thủ thư / Quản lý · Desktop | `UcCopyManagement` → `BookApiClient.AddCopiesAsync` → `BooksApiController.AddCopiesAsync` → `BookService.AddCopiesAsync(int,int,string)` → lặp tạo barcode, kiểm tra trùng và lưu. |
| 3.3.8 Độc giả và thẻ | Thủ thư · Desktop | `UcReaderManagement` → `ReadersApiController` → `FeeService.CreateAnnualFeeAsync(Guid,int)` → `ReaderService.IssueOrRenewCardAsync(Guid,int)` → tạo `ReaderFee`. Thu đủ phí ở sơ đồ 3.3.20 mới kích hoạt/gia hạn thẻ. |
| 3.3.9 Chính sách | Quản lý · Desktop | `UcPolicyManagement` → `PoliciesApiController.UpdatePolicyAsync(PolicyVm)` → `PolicyService.UpdatePolicyAsync(PolicyVm)` → `AdministrationService.SavePolicyAsync` → `PolicyVersion.Validate` → lưu phiên bản chính sách mới. |
| 3.3.10 Chi tiết sách và đánh giá | Khách / Độc giả · Web | `CatalogController.DetailsAsync(int)` → `BookService.GetBookDetailAsync(int)`; gửi đánh giá: `CatalogController.SubmitReviewAsync(ReviewVm)` → `ReviewService.SubmitReviewAsync(Guid,ReviewVm)` → kiểm tra lịch sử mượn → `Review.Create` hoặc cập nhật `Review`. |
| 3.3.11 Mượn tại quầy / xác nhận yêu cầu Web | Thủ thư · Desktop | `UcBorrowing.btnCreateLoan_Click` hoặc `btnConfirmWebRequest_Click` → `BorrowApiClient.CreateLoanAsync(CreateLoanDto)` → `BorrowsApiController.CreateLoanAsync(CreateLoanDto)` → `BorrowService.CreateLoanAsync(Guid,Guid,List<int>,int?)`. Service kiểm tra phí/phạt, hạn mức và `Reader.CanBorrow`; nhánh hợp lệ mở transaction, tạo `Loan`, chuyển bản sao sang ON_LOAN, gọi `BorrowRequest.Fulfill` nếu có, lưu rồi commit. |
| 3.3.12 Đặt trước sách | Độc giả · Web | `BorrowController.ReserveAsync(int)` → `ReservationService.PlaceReservationAsync(Guid,int)` → `ReaderService.CreateReservationAsync` → kiểm tra điều kiện và hàng đợi → `Reservation.Create` → lưu. |
| 3.3.13 Nhận trả và tính phạt | Thủ thư · Desktop | `UcReturn.btnConfirmReturn_Click` → `BorrowApiClient.ReturnBookAsync(ReturnBookDto)` → `BorrowsApiController.ReturnBookAsync(ReturnBookDto)` → `BorrowService.ReturnBookAsync(string,CopyCondition,Guid)` → `LibraryDbContext.GetOpenLoanByBarcodeAsync` → `FineService.CalculateFineAsync(Loan,DateTime,CopyCondition)`. Nhánh số phạt lớn hơn 0 tạo `Fine`; sau đó cập nhật `LoanItem`, `Loan.Close`, `BookCopy.UpdateConditionStatus`, lưu và commit. |
| 3.3.14 Gia hạn | Độc giả · Web; nhân viên · Desktop | Web: `BorrowController.ExtendAsync(int)` → `BorrowService.RenewLoanAsync(Guid,int,bool)`. Desktop: `UcLoanHistory` → `BorrowApiClient` → `BorrowsApiController` → `BorrowService.RenewLoanDateAsync`. Service kiểm tra hạn, số lần, phí/phạt và đặt trước; `Loan.CanRenew` kiểm tra nghiệp vụ trước khi cập nhật hạn trả. |
| 3.3.15 Phiếu phạt và thu phạt | Thủ thư · Desktop | `UcFineManagement` → `FinesApiController` → `FineService.CreateFineAsync(FineVm)` / `CollectFineAsync(int,decimal,DateTime)` → `Fine.Create` / `Fine.MarkPaid` → lưu. |
| 3.3.16 Duyệt đặt trước / nhận sách | Thủ thư · Desktop | `UcReservationManagement` → `ReservationsApiController.MarkReadyAsync` / `MarkPickedUpAsync` → `ReservationService.MarkReadyAsync` / `MarkPickedUpAsync` → gán bản sao bằng `Reservation.SetReady`; khi nhận sách, tạo phiếu mượn và cập nhật hàng đợi. |
| 3.3.17 Lịch sử mượn trả | Độc giả · Web; nhân viên · Desktop | Web: `BorrowController.HistoryAsync(HistoryFilterVm)` → `BorrowService.GetBorrowHistoryAsync(Guid?,HistoryFilterVm)`. Desktop: `UcLoanHistory` → `BorrowApiClient.GetBorrowHistoryAsync(Guid?,HistoryFilterVm)` → `BorrowsApiController.GetBorrowHistoryAsync` → truy vấn và phân trang. |
| 3.3.18 Thống kê và Excel | Thủ thư / Quản lý · Desktop | `UcStatistics` → `ReportApiClient.BuildLoanStatisticsAsync` / `ExportExcelAsync` → `ReportsApiController` → `ReportService.BuildLoanStatisticsAsync(DateTime,DateTime)` / `ExportExcelAsync(DateTime,DateTime)`. Báo cáo gồm tổng quan, lượt mượn, xếp hạng và sách quá hạn. |
| 3.3.19 Yêu cầu mượn Web | Độc giả · Web | `BorrowController.CreateRequestAsync(BorrowRequestVm)` → `BorrowService.SubmitBorrowRequestAsync(Guid,int)` → kiểm tra thẻ/phí/phạt/hạn mức → chọn bản sẵn sàng → tạo `BorrowRequest`, giữ bản đến hạn; yêu cầu hết hạn được giải phóng trước lần xử lý tiếp theo. |
| 3.3.20 Phí thẻ hằng năm | Độc giả · Web; thủ thư · Desktop | Web: `ReaderController.FeesAsync` → `FeeService.GetReaderFeesAsync(Guid)`. Desktop: `UcFeeManagement.btnCreateAnnualFee_Click` / `btnCollectFee_Click` → `FeeApiClient` → `FeesApiController` → `FeeService.CalculateAnnualFee` / `CreateAnnualFeeAsync` / `RecordPaymentAsync` → `ReaderFee.Create` / `MarkPaid` → `Reader.ExtendCardExpiry`. |

## Hợp đồng public theo sơ đồ lớp

Các chữ ký dưới đây được giữ trong mã nguồn C#; mỗi lớp domain, controller và service chính nằm trong file riêng cùng tên lớp.

| Lớp | Chữ ký public cần đối chiếu |
|---|---|
| `AccountController` | `RegisterAsync(RegisterVm): Task<IActionResult>`; `LoginAsync(LoginVm): Task<IActionResult>`; `LogoutAsync(): Task<IActionResult>`; `ProfileAsync(): Task<IActionResult>`; `UpdateProfileAsync(ProfileVm): Task<IActionResult>` |
| `CatalogController` | `IndexAsync(BookSearchVm): Task<IActionResult>`; `DetailsAsync(int bookId): Task<IActionResult>`; `SubmitReviewAsync(ReviewVm): Task<IActionResult>` |
| `BorrowController` | `CreateRequestAsync(BorrowRequestVm)`, `ReserveAsync(int bookId)`, `CancelReservationAsync(int reservationId)`, `ExtendAsync(int loanId)`, `HistoryAsync(HistoryFilterVm)` đều trả `Task<IActionResult>` |
| `ReaderController` | `FeesAsync(): Task<IActionResult>`; `CardStatusAsync(): Task<IActionResult>` |
| `FrmLogin` / `FrmMain` | `btnLogin_Click(object?,EventArgs): async void`; `ApplyRolePermissions(string): void` |
| `BorrowService` | `CreateLoanAsync(Guid,Guid,List<int>,int?): Task<OperationResult>`; `ReturnBookAsync(string,CopyCondition,Guid): Task<ReturnResult>`; `RenewLoanAsync(Guid,int,bool): Task<OperationResult>`; `GetBorrowHistoryAsync(Guid?,HistoryFilterVm): Task<PagedResult<BorrowHistoryVm>>` |
| `AuthService` | `RegisterReaderAsync(RegisterVm): Task<OperationResult>`; `AuthenticateAsync(string,string): Task<AuthResult>` |
| `StaffService` | `CreateStaffAsync(StaffVm): Task<OperationResult>`; `AssignRoleAsync(string,string): Task<OperationResult>` |
| `BookService` | `AddBookAsync(BookVm): Task<OperationResult>`; `AddCopiesAsync(int,int,string): Task<List<BookCopy>>`; `SearchBooksAsync(BookSearchVm): Task<PagedResult<BookListVm>>`; `GetBookDetailAsync(int): Task<BookDetailVm>` |
| `ReviewService` | `SubmitReviewAsync(Guid,ReviewVm): Task<OperationResult>` |
| `ReaderService` | `GetReaderProfileAsync(Guid): Task<ProfileVm>`; `UpdateReaderProfileAsync(Guid,ProfileVm): Task<OperationResult>`; `IssueOrRenewCardAsync(Guid,int): Task<ReaderFee>`; `GetReaderFeesAsync(Guid): Task<List<ReaderFeeVm>>` |
| `FeeService` | `CalculateAnnualFee(decimal,int): decimal`; `CreateAnnualFeeAsync(Guid,int): Task<ReaderFee>`; `RecordPaymentAsync(int,decimal,DateTime): Task<OperationResult>` |
| `FineService` | `CalculateFineAsync(Loan,DateTime,CopyCondition): Task<decimal>`; `CreateFineAsync(FineVm): Task<Fine>`; `CollectFineAsync(int,decimal,DateTime): Task<OperationResult>` |
| `ReservationService` | `PlaceReservationAsync(Guid,int): Task<OperationResult>` |
| `PolicyService` | `GetCurrentPolicyAsync(): Task<PolicyVersion>`; `UpdatePolicyAsync(PolicyVm): Task<OperationResult>` |
| `ReportService` | `BuildLoanStatisticsAsync(DateTime,DateTime): Task<StatisticsVm>`; `ExportExcelAsync(DateTime,DateTime): Task<byte[]>` |
| `BorrowApiClient` | `CreateLoanAsync(CreateLoanDto): Task<OperationResult>`; `ReturnBookAsync(ReturnBookDto): Task<ReturnResult>`; `GetBorrowHistoryAsync(Guid?,HistoryFilterVm): Task<PagedResult<BorrowHistoryVm>>` |
| `FeeApiClient` | `CreateAnnualFeeAsync(CreateFeeDto): Task<ReaderFeeDto>`; `RecordPaymentAsync(int,PayFeeDto): Task<OperationResult>` |
| `ReportApiClient` | `ExportExcelAsync(DateTime,DateTime): Task<byte[]>` |
| `Reader`, `Loan`, `ReaderFee`, `Fine`, `BookCopy`, `LibraryDbContext` | `Reader.CanBorrow(PolicyVersion,bool,bool,int): ValidationResult`; `Reader.ExtendCardExpiry(DateTime): void`; `Loan.CanRenew(PolicyVersion,bool): ValidationResult`; `Loan.Close(DateTime): void`; `ReaderFee.CalculateAmount(decimal,int): decimal`; `ReaderFee.MarkPaid(decimal,DateTime): bool`; `Fine.Create(...)`; `BookCopy.UpdateConditionStatus(CopyCondition): void`; `LibraryDbContext.HasUnpaidFineAsync(Guid)`, `HasUnpaidFeeAsync(Guid)`, `BeginTransactionAsync()`, `SaveChangesAsync()` |

## Tầng xử lý, nhánh và lỗi

- Luồng Web đi từ Razor form → MVC controller → service → domain / `LibraryDbContext` → SQL Server. Luồng Desktop đi từ WinForms control → typed API client → API controller → service → domain / `LibraryDbContext` → SQL Server.
- Tạo phiếu mượn kiểm tra đầu vào, vai trò, phí/phạt, thẻ, hạn mức và quá hạn trước transaction. Nhánh không hợp lệ trả `OperationResult` lỗi; nhánh hợp lệ mới bắt đầu transaction và thực hiện các bước tạo phiếu theo sơ đồ.
- Nhận trả giữ nhánh `fineAmount > 0`; `BorrowService` đưa riêng bản sao đang trả vào ngữ cảnh tính phạt để một phiếu nhiều bản sao không lấy nhầm hạn trả. Khoản phạt và cập nhật trả được lưu trong cùng transaction.
- Các thao tác hàng loạt và phân trang dùng vòng lặp tại nơi cần thiết: tạo bản sao, giải phóng yêu cầu hết hạn và tải các trang quá hạn khi xuất báo cáo.
- `BusinessException` được chuyển thành mã lỗi HTTP ở middleware; các luồng MVC hiển thị lỗi qua `ModelState` hoặc `TempData`; các service theo hợp đồng trả `OperationResult` cho nhánh nghiệp vụ thất bại. API quản trị được chặn bằng role và endpoint authorization.

## Cấu trúc mã nguồn sau khi tách lớp

- `Library.Core/Domain`: mỗi entity như `Reader`, `Book`, `Loan`, `LoanItem`, `ReaderFee`, `Fine`, `Reservation`, `Review` có file cùng tên.
- `Library.Server/Controllers`: mỗi controller Web/API có file riêng cùng tên controller.
- `Library.Server/Services`: `BookService.cs`, `BorrowService.cs`, `ReaderService.cs` và các service theo nghiệp vụ đều tách riêng.
- `Library.Desktop/Controls`: 12 màn hình quản trị theo PRD: `UcStaffManagement`, `UcBookManagement`, `UcCopyManagement`, `UcReaderManagement`, `UcFeeManagement`, `UcFineManagement`, `UcPolicyManagement`, `UcBorrowing`, `UcReturn`, `UcReservationManagement`, `UcLoanHistory`, `UcStatistics`.

## Kiểm tra trong lần cập nhật này

- `Library.Core`, `Library.Server` và `Library.Desktop` đã biên dịch riêng, không warning/error. Build dùng thư mục đầu ra kiểm tra để tránh đụng file DLL đang được server chạy sử dụng.
- Chưa chạy bộ kiểm thử tự động và chưa xác nhận thao tác với SQL Server đang chạy.
