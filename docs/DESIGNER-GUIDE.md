# Hướng dẫn tìm code trong Windows Forms

## Form đăng nhập và cửa sổ chính

| Màn hình | File code | Hàm quan trọng |
|---|---|---|
| Đăng nhập | `src/Library.Desktop/FrmLogin.cs` | `btnLogin_Click` kiểm tra thông tin, gọi API login và chỉ mở cửa sổ chính khi xác thực thành công. |
| Cửa sổ quản trị | `src/Library.Desktop/FrmMain.cs` | `ApplyRolePermissions(string role)` ẩn các tab chỉ dành cho Manager; các handler `*_Load` kết nối API tới control tương ứng. |

## Màn hình theo nghiệp vụ PRD

| Control | File code | Chức năng / handler để bắt đầu đọc |
|---|---|---|
| `UcStaffManagement` | `Controls/UcStaffManagement.cs` | Tìm kiếm, tạo/cập nhật tài khoản và vai trò nhân viên. |
| `UcBookManagement` | `Controls/UcBookManagement.cs` | Danh mục sách, tìm kiếm và lưu đầu sách. |
| `UcCopyManagement` | `Controls/UcCopyManagement.cs` | Tạo lô bản sao, tìm và cập nhật bản sao. |
| `UcReaderManagement` | `Controls/UcReaderManagement.cs` | Tra cứu/cập nhật hồ sơ độc giả. |
| `UcFeeManagement` | `Controls/UcFeeManagement.cs` | `btnCreateAnnualFee_Click`, `btnCollectFee_Click`. |
| `UcFineManagement` | `Controls/UcFineManagement.cs` | Tạo và thu khoản phạt. |
| `UcPolicyManagement` | `Controls/UcPolicyManagement.cs` | Đọc/cập nhật chính sách thư viện; tab dành cho Manager. |
| `UcBorrowing` | `Controls/UcBorrowing.cs` | `btnCreateLoan_Click`, `btnConfirmWebRequest_Click`. |
| `UcReturn` | `Controls/UcReturn.cs` | `btnConfirmReturn_Click`. |
| `UcReservationManagement` | `Controls/UcReservationManagement.cs` | Duyệt đặt trước, giữ bản và xác nhận nhận sách. |
| `UcLoanHistory` | `Controls/UcLoanHistory.cs` | Tìm lịch sử, xem tình trạng và gia hạn khoản mượn. |
| `UcStatistics` | `Controls/UcStatistics.cs` | Tải thống kê và xuất Excel. |

## Designer và code-behind

Các màn `FrmLogin`, `FrmMain`, `UcStaffManagement`, `UcBookManagement`, `UcCopyManagement`, `UcBorrowing`, `UcLoanHistory`, `UcPolicyManagement`, `MetadataControl` có file `.Designer.cs` và `.resx` tương ứng. Mở file `.cs` rồi bấm `Shift+F7` để mở Designer. Handler của các nút nghiệp vụ được nối trong Designer hoặc ở constructor của chính control.

Các control còn lại được dựng trực tiếp bằng code trong file `.cs`; mở file đó để chỉnh bố cục và handler. Tên lớp `Uc...` là tên dùng để đối chiếu với sơ đồ lớp PRD. Mọi lời gọi API nghiệp vụ đi qua client trong `Services`, rồi tới controller và service cùng tên nghiệp vụ phía server.
