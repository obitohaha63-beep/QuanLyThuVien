# 3.9. Thành phần giao diện và ánh xạ tới source hiện tại

Tài liệu này ghi tên trang, form/control, model và điểm vào xử lý theo source trong `src/`. File `.cshtml` là Razor View; control quản trị là Windows Forms. Không có `LoginView`, `CatalogIndexView` hay lớp `UcFeeManagement` trong thư mục Views.

## 3.9.1. Phân hệ Web

| Trang | View và model hiển thị | Input/nghiệp vụ | Điểm vào source |
|---|---|---|---|
| Danh mục sách | `Views/Catalog/Index.cshtml`; `PagedResult<BookListVm>` | Lọc `q`, `category`, `author`, `publisher`, `yearFrom`, `yearTo`, `sort`, `available`; phân trang | `CatalogController.IndexAsync(BookSearchVm)` → `IBookService.SearchBooksAsync` |
| Chi tiết sách | `Views/Catalog/Details.cshtml`; View khai báo `BookDto`, controller lấy chi tiết qua `IBookService.GetBookDetailAsync` | Gửi yêu cầu mượn hoặc đặt trước; độc giả gửi/cập nhật `ReviewVm` (`BookId`, `Stars`, `Comment`) | `CatalogController.DetailsAsync(int)`; `CatalogController.SubmitReviewAsync(ReviewVm)`; `BorrowController.CreateRequestAsync(BorrowRequestVm)` / `ReserveAsync(int)` |
| Đăng nhập | `Views/Account/Login.cshtml`; `LoginVm` | `UserName`, `Password`; website dành cho độc giả | `AccountController.LoginAsync(LoginVm)` → `IAuthService.AuthenticateAsync`; đăng nhập cookie qua `SignInManager` |
| Đăng ký | `Views/Account/Register.cshtml`; `RegisterVm` | Tên, email, điện thoại, địa chỉ và mật khẩu | `AccountController.RegisterAsync(RegisterVm)` → `IAuthService.RegisterReaderAsync` |
| Hồ sơ | `Views/Account/Profile.cshtml`; `ProfileVm` | Cập nhật thông tin; đổi mật khẩu; hiển thị phí thẻ và phạt | `AccountController.ProfileAsync`, `UpdateProfileAsync(ProfileVm)`, `ChangePassword(ChangePasswordRequest)`, `LogoutAsync()` |
| Lịch sử của tôi | `Views/MyLoans/Index.cshtml`; `Page<LoanDto>` | Lọc `active`, `from`, `to`, `page`; hiển thị lịch sử, yêu cầu mượn, đặt trước, phí và phạt | `MyLoansController.Index(...)`; các POST gia hạn/hủy đi qua `BorrowController` |
| Chi tiết giao dịch | `Views/MyLoans/Details.cshtml` | Xem các bản sao trong một phiếu | `MyLoansController.Details(int, int)` |
| Phí thẻ | `Views/Reader/Fees.cshtml` | Xem trạng thái thẻ và các kỳ phí | `ReaderController.FeesAsync()` → `IFeeService` |

Website hỗ trợ độc giả. Nhân viên dùng ứng dụng Desktop. Các POST của Web có antiforgery token và controller kiểm tra role Reader tại action hoặc controller.

## 3.9.2. Ứng dụng quản trị Desktop

`FrmMain` có các tab: **Mượn / Trả**, **Trả sách**, **Đầu sách**, **Bản sao**, **Tài khoản**, **Độc giả / Phí / Báo cáo**, **Lịch sử / Quá hạn**, **Danh mục**, **Chính sách**. Tab Danh mục và Chính sách chỉ được giữ lại cho Manager. Phí, phạt, đặt trước và thống kê được đặt bên trong `UcReaderManagement`.

| Form/control | Chức năng hiện có | Điểm vào Desktop → client → server |
|---|---|---|
| `FrmLogin` | Nhập URL, tài khoản và mật khẩu; Enter kích hoạt nút đăng nhập | `btnLogin_Click` → `AuthApiClient.LoginAsync` → `LibraryApiClient.LoginAsync` → `AuthApiController.LoginAsync` (`POST /api/auth/login`), sau đó tải user (`GET /api/auth/me`) |
| `UcBorrowing` | Tìm/chọn độc giả, nhập barcode; có tab hàng chờ yêu cầu mượn Web | `btnCreateLoan_Click` → `CopyApiClient.ResolveBarcodesAsync` → `BorrowApiClient.CreateLoanAsync` → `BorrowsApiController` → `BorrowService.CreateLoanAsync` |
| `UcBorrowing` – yêu cầu Web | Chọn yêu cầu `PENDING`, tra cứu độc giả và barcode đang giữ, tạo phiếu mượn kèm request ID | `btnConfirmWebRequest_Click` → `StaffApiClient.SearchUsersAsync` + `CopyApiClient.ResolveBarcodesAsync` + `BorrowApiClient.CreateLoanAsync`; client gửi tạo phiếu tới `/api/borrows` |
| `UcReturn` | Nhập barcode và tình trạng bản sao GOOD/DAMAGED/LOST để xác nhận trả | `btnConfirmReturn_Click` → `BorrowApiClient.ReturnBookAsync` → `BorrowsApiController.ReturnBookAsync` → `BorrowService.ReturnBookAsync` |
| `UcBookManagement` | Tìm, tạo, sửa, xóa đầu sách và nạp danh mục | `BookApiClient` → `BooksApiController` → `BookService` |
| `UcCopyManagement` | Chọn đầu sách, tìm và quản lý bản sao | `CopyApiClient` → `CopiesApiController` (`/api/books/copies`, bí danh `/api/copies`); lô bản sao được xử lý bởi `BookService` qua API Books |
| `UcStaffManagement` | Tìm tài khoản; tạo/cập nhật và đổi vai trò theo quyền | `StaffApiClient` → `StaffApiController` → `StaffService`; thao tác quản trị cần Manager ở API |
| `UcReaderManagement` | Tìm độc giả, sửa thông tin/thẻ; chứa các trang con về phí, phạt, đặt trước và báo cáo | `ReaderApiClient` → `ReadersApiController` → `ReaderService`; gửi độc giả đang chọn tới các control con |
| `UcFeeManagement` | Tạo phí năm, ghi nhận khoản thanh toán, tải lại; yêu cầu chọn độc giả | `btnCreateAnnualFee_Click`, `btnCollectFee_Click` → `FeeApiClient` → `FeesApiController` → `FeeService` |
| `UcFineManagement` | Tải toàn bộ khoản phạt hoặc lọc theo độc giả; thu khoản phạt đang chọn | `FineApiClient` → `FinesApiController` → `FineService` |
| `UcReservationManagement` | Xem hàng chờ, giữ bản, xác nhận nhận sách hoặc hủy | `ReservationApiClient` → `ReservationsApiController` → `ReservationService` |
| `UcLoanHistory` | Lọc/phân trang lịch sử; gia hạn khoản đang mượn | `BorrowApiClient` → `BorrowsApiController` → `BorrowService` |
| `UcStatistics` | Dashboard, lượt mượn theo tháng, sách/độc giả nổi bật, sách quá hạn; xuất CSV/XLSX | `ReportApiClient` → `ReportsApiController` → `ReportService` |
| `MetadataControl` | Quản lý metadata danh mục | `MetadataApiClient` → `MetadataApiController`; role Manager |
| `UcPolicyManagement` | Xem/cập nhật chính sách | `PolicyApiClient` → `PoliciesApiController` (`/api/policy`, `/api/policies`) → `PolicyService`; role Manager |

## 3.9.3. Các route API tham chiếu

| Phân hệ | Route đang được khai báo |
|---|---|
| Xác thực Desktop | `/api/auth` |
| Nhân viên | `/api/users`, bí danh `/api/staff` |
| Sách | `/api/books`; tìm kiếm có `/api/books/search` |
| Bản sao | `/api/books/copies`, bí danh `/api/copies` |
| Phiếu mượn / trả | `/api/borrows`, bí danh `/api/borrows/loans`; controller tương thích cũ `/api/loans` cũng tồn tại |
| Yêu cầu mượn Web | `/api/borrow-requests` |
| Độc giả | `/api/readers` |
| Phí thẻ / tiền phạt | `/api/fees`, `/api/fines` |
| Đặt trước | `/api/reservations` |
| Báo cáo | `/api/reports` |
| Metadata / chính sách | `/api/metadata`, `/api/policy`, `/api/policies` |

WinForms không gửi HTTP trực tiếp từ UserControl: màn hình gọi client trong `Library.Desktop/Services`, các client dùng `LibraryApiClient` và `ApiClientBase`. Controller API tiếp nhận request và gọi service; truy vấn lưu trữ đi qua EF Core/`LibraryDbContext`.
