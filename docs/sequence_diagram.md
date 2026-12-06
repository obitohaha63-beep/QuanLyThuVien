Dựa trên nội dung báo cáo, dưới đây là mô tả chi tiết cho tất cả 20 Sequence Diagram trong tài liệu:

1. Sequence Diagram Đăng ký tài khoản độc giả trực tuyến (Web Portal)

Sequence diagram mô tả quy trình đăng ký tài khoản độc giả qua Web Portal (ASP.NET Core MVC), thông qua Controller, Service và Identity.

Quy trình gồm các bước chính:

RegisterView gửi RegisterVm đến AccountController.RegisterAsync(model).
AccountController gọi AuthService.RegisterReaderAsync(model).
AuthService kiểm tra trùng email qua Users.AnyAsync(u => u.Email == model.Email) trên LibraryDbContext.
Hệ thống có hai trường hợp (alt):
Nếu email khả dụng & dữ liệu hợp lệ: Gọi UserManager<ApplicationUser>.CreateAsync(appUser, password), AddToRoleAsync(appUser, "Reader"), khởi tạo Reader.CreatePending(userId, model), sau đó SaveChangesAsync() → trả về thành công.
Nếu email đã tồn tại: AuthService trả về OperationResult.Fail("Email đã tồn tại"), AccountController trả về View(model) kèm thông báo lỗi.
2. Sequence Diagram Đăng nhập hệ thống (Kênh Web Portal -- Cookie Auth)

Sequence diagram mô tả quy trình đăng nhập bằng Cookie Authentication trên Web Portal.

Quy trình gồm các bước chính:

LoginView gọi AccountController.LoginAsync(model).
AccountController gọi AuthService.AuthenticateAsync().
AuthService dùng UserManager<ApplicationUser>.FindByNameAsync() và GetRolesAsync().
Xác thực qua SignInManager<ApplicationUser>.PasswordSignInAsync().
Hệ thống có hai trường hợp (alt):
Nếu đúng thông tin: Cấp Cookie Auth, chuyển hướng sang danh mục sách.
Nếu sai thông tin: Trả về AuthResult.Fail("Sai thông tin đăng nhập"), hiển thị lại LoginView kèm lỗi.
3. Sequence Diagram Đăng nhập hệ thống (Kênh Desktop WinForms -- JWT Bearer)

Sequence diagram mô tả quy trình đăng nhập trên Desktop WinForms sử dụng JWT Bearer Token.

Quy trình gồm các bước chính:

FrmLogin gọi AuthApiClient.LoginAsync(dto) gửi POST /api/auth/login.
AuthApiController.LoginAsync() gọi AuthService.AuthenticateAsync() (dùng FindByNameAsync, CheckPasswordAsync, GetRolesAsync).
Hệ thống có hai trường hợp (alt):
Nếu hợp lệ: Cấp JWT Bearer Token, mở FrmMain.ApplyRolePermissions(role).
Nếu sai mật khẩu, tài khoản bị khóa hoặc sai vai trò: Trả về 401 Unauthorized.
4. Sequence Diagram Quản lý tài khoản cá nhân (Web Portal)

Sequence diagram mô tả quy trình xem và cập nhật hồ sơ cá nhân độc giả trên Web Portal.

Quy trình gồm các bước chính:

ProfileView gọi AccountController.ProfileAsync() và UpdateProfileAsync(ProfileVm).
Controller gọi ReaderService.GetReaderProfileAsync(readerId: Guid) và UpdateReaderProfileAsync(readerId, model).
Cập nhật thực thể Reader qua Reader.UpdateProfile(phone, address).
Lưu thay đổi qua LibraryDbContext.SaveChangesAsync().
5. Sequence Diagram Quản lý nhân viên và phân quyền (WinForms - Manager)

Sequence diagram mô tả quy trình tạo tài khoản nhân viên (thủ thư/quản lý) trên WinForms.

Quy trình gồm các bước chính:

UcStaffManagement gọi StaffApiClient.CreateStaffAsync(dto) gửi POST /api/staff.
StaffApiController.CreateStaffAsync() gọi StaffService.CreateStaffAsync(dto).
StaffService kiểm tra trùng tên đăng nhập qua UserManager<ApplicationUser>.FindByNameAsync(dto.UserName).
Hệ thống có hai trường hợp (alt):
Nếu tài khoản chưa tồn tại, vai trò hợp lệ (Librarian/Manager) và không tự khóa chính mình (!IsSelfLock): Gọi UserManager.CreateAsync(), AddToRoleAsync(), khởi tạo Staff.Create(), lưu qua Staffs.Add(staff) & SaveChangesAsync().
Ngược lại: Trả về OperationResult.Fail() → StaffApiController phản hồi 400 Bad Request (BR-10).
6. Sequence Diagram Quản lý sách: Thêm đầu sách mới (WinForms)

Sequence diagram mô tả quy trình thêm đầu sách mới trên WinForms (mẫu ví dụ của người dùng).

Quy trình gồm các bước chính:

UcBookManagement gửi yêu cầu thêm sách (AddBookAsync) đến BookApiClient.
BookApiClient gửi request POST đến BooksApiController kèm dữ liệu sách và Bearer JWT.
BooksApiController tiếp nhận yêu cầu và gọi BookService để xử lý.
BookService kiểm tra mã ISBN đã tồn tại trong cơ sở dữ liệu hay chưa thông qua Books.AnyAsync(b => b.ISBN == model.ISBN) trên LibraryDbContext.
Hệ thống có hai trường hợp (alt):
Nếu ISBN chưa tồn tại: Tạo đối tượng Book.CreateFrom(model), thêm vào cơ sở dữ liệu và lưu thay đổi qua SaveChangesAsync(). Trả về kết quả thành công, giao diện hiển thị thông báo thành công và tải lại danh sách sách.
Nếu ISBN đã tồn tại: Trả về lỗi (HTTP 409 Conflict) với thông báo "Trùng mã ISBN" để hiển thị trên giao diện.
7. Sequence Diagram Tra cứu / Tìm kiếm sách đa tiêu chí (Web Portal)

Sequence diagram mô tả quy trình tìm kiếm sách đa tiêu chí trên Web Portal.

Quy trình gồm các bước chính:

CatalogIndexView gửi bộ lọc BookSearchVm đến CatalogController.IndexAsync(filter).
Controller gọi BookService.SearchBooksAsync(filter).
BookService thực thi truy vấn LINQ trên LibraryDbContext: Books.Include(b => b.BookAuthors).ThenInclude(ba => ba.Author).Include(b => b.Category).Include(b => b.BookCopies).Where(...).Skip(...).Take(...).ToListAsync().
Trả về PagedResult<BookListVm> kèm số bản sao sẵn sàng.
8. Sequence Diagram Quản lý bản sao sách vật lý: Thêm lô bản sao (WinForms)

Sequence diagram mô tả quy trình thêm nhiều bản sao vật lý cho một đầu sách.

Quy trình gồm các bước chính:

UcCopyManagement gọi BookApiClient.AddCopiesAsync(bookId, quantity, shelf).
BooksApiController.AddCopiesAsync() gọi BookService.AddCopiesAsync().
Vòng lặp loop [i = 1 .. quantity]:
Sinh mã vạch duy nhất qua BookCopy.GenerateUniqueBarcode(bookId, i).
Kiểm tra trùng qua BookCopies.AnyAsync(c => c.Barcode == barcode) trên LibraryDbContext.
Khởi tạo BookCopy.Create().
Lưu hàng loạt qua BookCopies.AddRange(copies) & SaveChangesAsync().
9. Sequence Diagram Quản lý độc giả và cấp / gia hạn thẻ thư viện (WinForms)

Sequence diagram mô tả quy trình cấp mới hoặc gia hạn thẻ thư viện cho độc giả.

Quy trình gồm các bước chính:

UcReaderManagement gọi ReaderApiClient.IssueOrRenewCardAsync(readerId: Guid, years).
ReadersApiController gọi ReaderService.IssueOrRenewCardAsync(readerId, years).
ReaderService truy vấn hồ sơ độc giả qua Readers.FirstOrDefaultAsync(r => r.ReaderId == readerId) trên LibraryDbContext.
Ủy quyền cho FeeService.CreateAnnualFeeAsync(readerId, years) tính kỳ phí năm.
Cập nhật hạn thẻ qua thực thể Reader.ExtendCardExpiry(fee.FeePeriodEnd) (tách riêng lifeline FeeService và Reader).
Lưu qua SaveChangesAsync().
10. Sequence Diagram Quản lý quy định mượn -- trả, mức phạt & phí năm (WinForms -- Manager)

Sequence diagram mô tả quy trình cấu hình quy định mượn trả và phí.

Quy trình gồm các bước chính:

UcPolicyManagement gọi PolicyApiClient.UpdatePolicyAsync(dto).
PoliciesApiController.UpdatePolicyAsync() gọi PolicyService.UpdatePolicyAsync(model).
PolicyService khởi tạo PolicyVersion.Create(model) và kiểm tra hợp lệ qua PolicyVersion.Validate().
Hệ thống có hai trường hợp (alt):
Nếu tham số hợp lệ: Lưu phiên bản quy định mới qua PolicyVersions.Add(policy) & SaveChangesAsync().
Nếu tham số ≤ 0 hoặc không hợp lệ: PoliciesApiController trả về 400 Bad Request và hiển thị thông báo lỗi.
11. Sequence Diagram Xem chi tiết sách và gửi đánh giá sao (Web Portal)

Sequence diagram mô tả xem chi tiết sách và gửi đánh giá sao.

Quy trình gồm các bước chính:

CatalogDetailsView gọi CatalogController.DetailsAsync(bookId) qua BookService.GetBookDetailAsync(bookId) (truy vấn Books.Include(...).FirstOrDefaultAsync(...) trên LibraryDbContext) để hiển thị tồn kho bản sao.
Khi độc giả gửi đánh giá: CatalogController.SubmitReviewAsync(model) gọi ReviewService.SubmitReviewAsync(readerId: Guid, model).
ReviewService kiểm tra lịch sử mượn qua Loans.AnyAsync(...) trên LibraryDbContext.
Hệ thống có hai trường hợp (alt):
Nếu đã từng mượn đầu sách: Lưu nhận xét qua Reviews.Add(Review.Create(...)) & SaveChangesAsync().
Nếu chưa mượn: Trả về OperationResult.Fail("Cần mượn sách trước khi đánh giá") (BR-09).
12. Sequence Diagram Lập phiếu mượn tại quầy / xác nhận yêu cầu Web (WinForms -- Bắt buộc)

Sequence diagram mô tả quy trình lập phiếu mượn tại quầy (có xử lý giao dịch).

Quy trình gồm các bước chính:

UcBorrowing gọi BorrowApiClient.CreateLoanAsync(dto) → BorrowsApiController → BorrowService.CreateLoanAsync().
BorrowService kiểm tra nợ phí/phạt qua ReaderFees.AnyAsync(...) và Fines.AnyAsync(...) trên LibraryDbContext, gọi Reader.CanBorrow().
Hệ thống có hai nhánh (alt):
Nhánh hợp lệ: Mở giao dịch BeginTransactionAsync(), khởi tạo Loan.Create(), cập nhật BookCopy.MarkOnLoan() và BorrowRequest.Fulfill(), lưu qua SaveChangesAsync() & CommitAsync().
Nhánh else (thẻ hết hạn, nợ phí năm, nợ phạt, vượt MaxLoans, bản sao bận): Không mở transaction, trả về OperationResult.Fail(reason) → 400 Bad Request → UcBorrowing gọi ShowErrorAlert(reason).
13. Sequence Diagram Đặt trước sách khi hết bản sao sẵn sàng (Web Portal)

Sequence diagram mô tả quy trình đặt trước (reservation) sách khi hết bản sao.

Quy trình gồm các bước chính:

Độc giả bấm đặt trước trên CatalogDetailsView, gọi BorrowController.ReserveAsync(bookId).
ReservationService.PlaceReservationAsync(readerId: Guid, bookId).
Truy vấn LibraryDbContext: BookCopies.FirstOrDefaultAsync(...), ReaderFees.AnyAsync(...) và Reservations.AnyAsync(...).
Hệ thống có hai trường hợp (alt):
Nếu hết bản sao Available, không nợ phí và chưa đặt trùng: Khởi tạo Reservation.Create(readerId, bookId), lưu qua Reservations.Add(res) & SaveChangesAsync().
Ngược lại: Từ chối đặt trước, trả về thông báo lỗi theo quy tắc BR-05.
14. Sequence Diagram Nhận trả sách kèm tự động tính phạt trả muộn / hư hỏng (WinForms)

Sequence diagram mô tả quy trình nhận trả sách và tự động tính phạt.

Quy trình gồm các bước chính:

UcReturn gọi BorrowApiClient.ReturnBookAsync(dto) → BorrowsApiController.ReturnBookAsync() → BorrowService.ReturnBookAsync(copyBarcode, condition, staffId: Guid).
BorrowService tìm phiếu mượn mở qua Loans.Include(l => l.LoanItems).ThenInclude(li => li.BookCopy).FirstOrDefaultAsync(...) trên LibraryDbContext.
Hệ thống có hai trường hợp (alt):
Nếu tìm thấy phiếu mở (loan != null): Gọi FineService.CalculateFineAsync(loan, now, condition) (khởi tạo Fine.Create() và thêm vào Fines nếu fineAmount > 0), đóng phiếu qua loan.Close(now), cập nhật tình trạng bản sao qua copy.UpdateConditionStatus(condition) (tách riêng lifeline FineService, Loan, BookCopy, Fine), lưu qua SaveChangesAsync().
Nếu không tìm thấy: BorrowsApiController trả về 404 Not Found.
15. Sequence Diagram Gia hạn sách đang mượn trực tuyến (Web Portal - Reader)

Sequence diagram mô tả quy trình gia hạn sách trên Web Portal.

Quy trình gồm các bước chính:

Độc giả bấm gia hạn trên BorrowHistoryView, gọi BorrowController.ExtendAsync(loanId).
BorrowService.RenewLoanAsync(readerId: Guid, loanId, false).
Nạp thông tin phiếu mượn, nợ phí và hàng đợi đặt trước từ LibraryDbContext (Loans.Include(l => l.PolicyVersion).FirstOrDefaultAsync(...), ReaderFees.AnyAsync(...), Reservations.AnyAsync(...)).
Gọi loan.CanRenew(loan.PolicyVersion, hasPendingReservation).
Hệ thống có hai trường hợp (alt):
Nếu đủ điều kiện và không nợ phí: Gọi loan.UpdateDueDate(loan.PolicyVersion.RenewalDays) và SaveChangesAsync().
Ngược lại (quá hạn, hết lượt gia hạn, có người đặt trước hoặc nợ phí): Trả về OperationResult.Fail theo BR-07.
16. Sequence Diagram Lập phiếu phạt và xác nhận thu tiền phạt tại quầy (WinForms)

Sequence diagram mô tả quy trình lập phiếu phạt và thu tiền phạt.

Quy trình gồm các bước chính:

UcFineManagement gọi FineApiClient.CollectFineAsync(fineId, dto) → FinesApiController.CollectFineAsync() → FineService.CollectFineAsync(fineId, dto.AmountPaid, dto.PaidAt).
FineService tìm phiếu phạt qua Fines.FindAsync(fineId) trên LibraryDbContext.
Hệ thống có hai trường hợp (alt):
Nếu phiếu phạt tồn tại và trạng thái Unpaid: Gọi fine.MarkPaid(amountPaid, paidAt) và SaveChangesAsync().
Ngược lại: FinesApiController trả về 400 Bad Request báo lỗi phiếu phạt không hợp lệ hoặc đã thanh toán.
17. Sequence Diagram Duyệt đặt trước và xác nhận độc giả lấy sách (WinForms)

Sequence diagram mô tả quy trình duyệt đặt trước và bàn giao sách.

Quy trình gồm các bước chính:

UcReservationManagement gọi ReservationApiClient.MarkReadyAsync(reservationId, copyId) → ReservationsApiController → ReservationService.MarkReadyAsync().
ReservationService nạp bản ghi qua Reservations.FindAsync(reservationId) và BookCopies.FindAsync(copyId) trên LibraryDbContext.
Cập nhật độc lập trên hai thực thể: res.SetReady(copyId, holdUntil) và copy.HoldForRequest() (tách riêng lifeline Reservation và BookCopy).
Lưu qua SaveChangesAsync().
Xác nhận bàn giao qua MarkPickedUpAsync(reservationId) → res.Complete() & SaveChangesAsync().
18. Sequence Diagram Tra cứu lịch sử mượn -- trả (Kênh Web Portal -- Độc giả)

Sequence diagram mô tả tra cứu lịch sử mượn trả cho độc giả trên Web Portal.

Quy trình gồm các bước chính:

BorrowHistoryView gọi BorrowController.HistoryAsync(filter).
BorrowService.GetBorrowHistoryAsync(readerId, filter) truy vấn dữ liệu cá nhân độc giả.
19. Sequence Diagram Tra cứu lịch sử mượn -- trả (Kênh Desktop WinForms -- Nhân viên)

Sequence diagram mô tả tra cứu lịch sử mượn trả toàn hệ thống cho nhân viên trên WinForms.

Quy trình gồm các bước chính:

UcLoanHistory gọi BorrowApiClient → BorrowsApiController → BorrowService.GetBorrowHistoryAsync(null, filter) tra cứu toàn hệ thống (không truyền readerId).
20. Sequence Diagram Thống kê hoạt động và xuất báo cáo Excel (.xlsx) (WinForms)

Sequence diagram mô tả thống kê và xuất báo cáo Excel.

Quy trình gồm các bước chính:

UcStatistics gọi ReportApiClient.BuildLoanStatisticsAsync(fromDate, toDate) và ExportExcelAsync(fromDate, toDate) tới ReportsApiController.
ReportService.BuildLoanStatisticsAsync() và ExportExcelAsync() (trả về byte[] tệp .xlsx).
Truy vấn tổng hợp số liệu từ LibraryDbContext:
Loans.Where(l => l.BorrowDate >= fromDate && l.BorrowDate <= toDate).ToListAsync()
ReaderFees.Where(...).ToListAsync()
Fines.Where(...).ToListAsync()
21. Sequence Diagram Độc giả gửi yêu cầu mượn sách trực tuyến trên Web (Web Portal)

Sequence diagram mô tả độc giả gửi yêu cầu mượn sách từ Web Portal.

Quy trình gồm các bước chính:

BorrowCreateView → BorrowController.CreateRequestAsync(model) → BorrowService.SubmitBorrowRequestAsync(readerId: Guid, model.BookId).
BorrowService kiểm tra điều kiện qua LibraryDbContext (Readers.FirstOrDefaultAsync(...), ReaderFees.AnyAsync(...), Fines.AnyAsync(...), BookCopies.FirstOrDefaultAsync(...)) và gọi reader.CanBorrow(...).
Hệ thống có hai trường hợp (alt):
Nếu đủ điều kiện BR-02 và còn bản sao Available: Mở giao dịch Database.BeginTransactionAsync(), khởi tạo BorrowRequest.Create(...), khóa giữ tạm bản sao qua availableCopy.HoldForRequest() (tách riêng lifeline Reader, BorrowRequest, BookCopy), lưu qua BorrowRequests.Add(req), SaveChangesAsync() & CommitAsync().
Ngược lại: Từ chối tạo giao dịch, hiển thị thông báo lỗi.
22. Sequence Diagram Quản lý phí sử dụng thẻ độc giả theo năm (Kênh Web Portal -- Xem kỳ phí)

Sequence diagram mô tả xem kỳ phí trên Web Portal.

Quy trình gồm các bước chính:

ReaderFeesView → ReaderController.FeesAsync() → FeeService.GetReaderFeesAsync().
23. Sequence Diagram Quản lý phí sử dụng thẻ độc giả theo năm (Kênh Desktop WinForms -- Lập & Thu phí)

Sequence diagram mô tả lập và thu phí trên WinForms.

Quy trình gồm các bước chính:

UcFeeManagement → FeeApiClient → FeesApiController → FeeService → ReaderFee & Reader → LibraryDbContext.
Ngăn else trả về 400 Bad Request khi số năm N < 1 hoặc trùng kỳ phí.