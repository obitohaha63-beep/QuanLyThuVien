# Hướng dẫn tìm và chỉnh giao diện Windows Forms

Các đường dẫn dưới đây tính từ thư mục gốc solution.

## Form đăng nhập và cửa sổ quản trị

| Màn hình | File | Điểm vào chính |
|---|---|---|
| Đăng nhập | `src/Library.Desktop/FrmLogin.cs` | `btnLogin_Click` xác thực qua `AuthApiClient`; chỉ mở cửa sổ chính khi API trả về phiên hợp lệ. |
| Cửa sổ chính | `src/Library.Desktop/FrmMain.cs` | `ApplyRolePermissions(string role)` ẩn tab Danh mục và Chính sách đối với role không phải Manager; các handler `*_Load` kết nối typed clients với UserControl. |

## Màn hình quản trị

| UserControl | File | Nghiệp vụ / điểm bắt đầu đọc |
|---|---|---|
| `UcBorrowing` | `src/Library.Desktop/Controls/UcBorrowing.cs` | Mượn tại quầy và hàng chờ yêu cầu mượn từ Web; `btnCreateLoan_Click`, `btnConfirmWebRequest_Click`. |
| `UcReturn` | `src/Library.Desktop/Controls/UcReturn.cs` | Nhận trả bản sao; `btnConfirmReturn_Click`. |
| `UcBookManagement` | `src/Library.Desktop/Controls/UcBookManagement.cs` | Tìm, tạo, cập nhật và xóa đầu sách. |
| `UcCopyManagement` | `src/Library.Desktop/Controls/UcCopyManagement.cs` | Nạp danh mục đầu sách, tạo và quản lý bản sao. |
| `UcStaffManagement` | `src/Library.Desktop/Controls/UcStaffManagement.cs` | Tra cứu nhân viên/tài khoản; tạo, cập nhật và phân quyền theo quyền API. |
| `UcReaderManagement` | `src/Library.Desktop/Controls/UcReaderManagement.cs` | Tra cứu độc giả; chứa các tab Độc giả/Thẻ, Phí thẻ, Tiền phạt, Yêu cầu/Đặt trước và Thống kê/Báo cáo. |
| `UcFeeManagement` | `src/Library.Desktop/Controls/UcFeeManagement.cs` | Tạo phí năm, ghi nhận thanh toán và tải lại phí; `btnCreateAnnualFee_Click`, `btnCollectFee_Click`. |
| `UcFineManagement` | `src/Library.Desktop/Controls/UcFineManagement.cs` | Tải danh sách khoản phạt và ghi nhận thanh toán; khi đã chọn độc giả thì lọc theo độc giả đó. |
| `UcReservationManagement` | `src/Library.Desktop/Controls/UcReservationManagement.cs` | Tải hàng chờ đặt trước, giữ bản, xác nhận nhận sách và hủy đặt trước. |
| `UcLoanHistory` | `src/Library.Desktop/Controls/UcLoanHistory.cs` | Lọc lịch sử, chuyển trang và gia hạn khoản mượn. |
| `UcStatistics` | `src/Library.Desktop/Controls/UcStatistics.cs` | Tải dashboard/bảng thống kê; xuất CSV hoặc Excel. |
| `MetadataControl` | `src/Library.Desktop/Controls/MetadataControl.cs` | Quản lý danh mục tác giả, thể loại và nhà xuất bản. |
| `UcPolicyManagement` | `src/Library.Desktop/Controls/UcPolicyManagement.cs` | Xem/cập nhật chính sách thư viện; chỉ Manager được mở tab. |

`UcReaderManagement` tạo và chứa các control phí, phạt, đặt trước và thống kê. Khi chọn độc giả, nó gửi hồ sơ đang chọn xuống các control liên quan; tab Tiền phạt cũng tải được toàn bộ khoản phạt khi chưa lọc độc giả.

## Mở Designer

Các lớp có cặp `.Designer.cs`/`.resx` hiện tại:

- `FrmLogin`, `FrmMain`
- `UcBorrowing`, `UcBookManagement`, `UcCopyManagement`, `UcLoanHistory`, `UcPolicyManagement`, `UcStaffManagement`
- `MetadataControl`

Mở file `.cs` tương ứng rồi chọn **View Designer** (hoặc nhấn `Shift+F7`) trong Visual Studio. Các màn còn lại tạo control trực tiếp trong file `.cs`, vì vậy bố cục và event handler nằm ngay trong code-behind. Với event bên trong một UserControl, chỉnh lớp UserControl đó thay vì event của control chứa nó trong `FrmMain`.

## Lần theo yêu cầu từ giao diện tới server

WinForms gọi các typed client trong `src/Library.Desktop/Services/`. Các client dùng chung `LibraryApiClient`/`ApiClientBase` để gửi yêu cầu tới Web API. Controller API chuyển tiếp tới service ở `src/Library.Server/Services/`; Razor MVC đi từ View tới controller MVC rồi service. Bảng ánh xạ theo từng tính năng nằm trong [UI-MAPPING-3.9.md](UI-MAPPING-3.9.md), còn chuỗi lớp và route nằm trong [PRD-TRACEABILITY.md](PRD-TRACEABILITY.md).
