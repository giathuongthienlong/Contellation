# Cơ sở dữ liệu HRM & UserManagement (Contellation)

Thư mục này chứa bộ script T-SQL thuần (tương thích **SQL Server 2019+**, 0 thư viện ngoài, có thể chạy lặp lại an toàn - *idempotent*) cho hệ thống **HRM** và **UserManagement** phục vụ tầng API và ứng dụng Contellation.

## Thứ tự khởi tạo khuyến nghị

1. Chạy `UserManagement.sql` để tạo cơ sở dữ liệu `[UserManagement]`, 7 vai trò gốc SQL Server (`db_hrm_*`), bảng tài khoản/phiên đăng nhập/RBAC, view đối chiếu metadata SQL Server và dữ liệu phân quyền mặc định.
2. Chạy `HRM.sql` để tạo cơ sở dữ liệu `[HRM]` với đầy đủ 5 phân hệ (giữ nguyên toàn bộ 19 bảng gốc đã nâng cấp kiểu dữ liệu/khóa ngoại + các bảng mở rộng), thủ tục tính KPI theo To-do Task và thủ tục tính lương chuẩn Việt Nam.
3. *(Tùy chọn cho môi trường kiểm thử)* Chạy `TestData.sql` (idempotent — chạy lại nhiều lần an toàn, kể cả trên CSDL đã có dữ liệu; không cần xóa database) để nạp đầy đủ dữ liệu mẫu đa công ty (`CMP_A`, `CMP_AB`, `CMP_AC`): phòng ban, chức vụ, 15 nhân sự, liên hệ, địa chỉ 3 cấp VN, gia đình, ngân hàng, hợp đồng, giấy tờ quá hạn, đánh giá thử việc, chế độ làm việc, quỹ phép, ca gãy, phân ca, chấm công tháng 12/2026, đủ 10 loại đơn từ, vi phạm & khiếu nại, khen thưởng, tài sản, đào tạo, To-do Task, kỳ lương & KPI 12/2026, thông báo nội bộ và các tài khoản mẫu theo từng công ty/vai trò.

> Sửa: `TestData.sql` tự bổ sung hồ sơ `NV001` nếu mã này chưa có trên CSDL hiện hữu, vì các bảng con tham chiếu `NV001`. Script không ghi đè hồ sơ hoặc tài khoản đã có. Nếu `UserId` hoặc CCCD của dữ liệu mẫu đã thuộc nhân sự khác, hồ sơ mẫu vẫn được tạo với cột bị trùng để trống và script in cảnh báo. Không cần drop database trước khi chạy lại.

## Tài khoản kiểm thử (sau khi chạy `TestData.sql`)

> Lưu ý: tên đăng nhập trên SQL Server không phân biệt chữ hoa/thường (CI_AS), mật khẩu phân biệt chữ hoa/thường (băm PBKDF2-HMAC-SHA512, 100.000 vòng).

| Tài khoản | Mật khẩu | Vai trò | Công ty & phạm vi | Phân hệ | Mã NV |
|---|---|---|---|---|---|
| `admin` | `Admin@123456` | `SYS_ADMIN` (Quản trị) | `CMP_A` (gồm AB, AC) | HRM, CRM | — |
| `nv001` | *(theo UserManagement.sql)* | `EMPLOYEE` (Nhân viên) | `CMP_AB` | HRM | `NV001` |
| `hr_a` | `HrA@123456` | `HR_MANAGER` (Quản lý NS) | `CMP_A` (gồm AB, AC) | HRM, CRM | `NVA002` |
| `payroll_a` | `Payroll@123456` | `PAYROLL_OFFICER` (C&B) | `CMP_A` (gồm AB, AC) | HRM | `NVA003` |
| `auditor_a` | `Auditor@123456` | `AUDITOR` (Chỉ đọc) | `CMP_A` (gồm AB, AC) | HRM | `NVA005` |
| `manager_ab` | `ManagerAB@123` | `DEPT_MANAGER` (Trưởng phòng) | `CMP_AB` (Self) | HRM, CRM | `NVAB001` |
| `lead_ab` | `LeadAB@123456` | `TEAM_LEAD` (Trưởng nhóm) | `CMP_AB` (Self) | HRM | `NVAB002` |
| `manager_ac` | `ManagerAC@123` | `DEPT_MANAGER` (Trưởng phòng) | `CMP_AC` (Self) | HRM | `NVAC001` |
| `nv_ac` | `NvAc@123456` | `EMPLOYEE` (Nhân viên) | `CMP_AC` (Self) | HRM | `NVAC002` |

## Kiến trúc liên kết `UserManagement` <-> `HRM` & SQL Server Roles

- **Liên kết nhân sự 1-1:** `[UserManagement].[dbo].[Users].[EmployeeId]` (`varchar(12)`) khớp trực tiếp với `[HRM].[dbo].[EmployeeInformation].[Id]` (và ngược lại qua cột `UserId`).
- **Phân quyền gắn với SQL Server:**
  - `db_hrm_sysadmin` (Cấp 1 - Toàn quyền / `db_owner`)
  - `db_hrm_hr_manager` (Cấp 2 - Quản lý Nhân sự)
  - `db_hrm_payroll_officer` (Cấp 3 - Chuyên viên Lương - Bảo hiểm - Thuế TNCN)
  - `db_hrm_dept_manager` (Cấp 4 - Trưởng phòng ban)
  - `db_hrm_team_lead` (Cấp 5 - Trưởng nhóm)
  - `db_hrm_employee` (Cấp 6 - Nhân viên tự phục vụ)
  - `db_hrm_auditor` (Cấp 7 - Kiểm toán / Chỉ đọc)
- Thủ tục `sp_SyncUserToSqlRole`, `sp_CheckUserPermission`, `sp_LoginUser` và view `vw_UserEffectiveSqlRoles` truy vấn trực tiếp `sys.database_principals`, `sys.database_role_members`, `IS_MEMBER()` và `IS_SRVROLEMEMBER()`, đồng thời áp dụng nguyên tắc **DENY thắng ALLOW** giống SQL Server.

## 5 Phân hệ trong `HRM.sql`

1. **Quản lý Nhân sự:** Thông tin cá nhân (CCCD, MST, BHXH, người phụ thuộc, ngân hàng), liên hệ (`EmployeeContact`), địa chỉ đa cấp (EmployeeAddress lưu Ward2025Id cho địa chỉ 2 cấp VnWard2025 -> VnProvince2025; địa chỉ cũ giữ WardId nối tới VnWard -> VnDistrict -> VnProvince), bằng cấp (`Education`), chứng chỉ (`Catificate`), bảo hiểm & quyền lợi (`Insurance`, `EmployeeInsurance`, `CompanyPolicy`, `EmployeePolicy`), kinh nghiệm (`WorkHistory`), chức vụ – chức danh (`CompanyPosition`, `EmployeePosition`) và cây phòng ban (`Department`, `EmployeeDepartmentHistory`).
2. **Ca làm việc & Chấm công:** `ShiftType` (có Part-time, Ca gãy), `WorkShift`, `WorkShiftSegment` (các khung giờ của ca, ca gãy có 2 khung), `EmployeeShiftSchedule`, `AttendanceLog`, `Timesheet`, `PublicHoliday`, `LeaveType`, `LeaveRequest`, `OvertimeRequest`.
3. **To-do Task theo cấp bậc / phòng ban:** `TodoTask`, `TodoTaskHistory`, `TodoTaskComment` với đúng 3 bước trạng thái bắt buộc (`Assigned` -> `Testing` -> `Completed`) và chấm điểm thang 10 (`Score10`) tự động quy đổi sang thang 5 sao (`StarRating` PERSISTED).
4. **Tính lương chuẩn Việt Nam & KPI tạm tính theo To-do Task:** `VnPayrollConfig`, `VnPitTaxBracket` (7 bậc lũy tiến 5%–35%), `EmployeeContract`, `EmployeeAllowance`, `EmployeeKpiSummary`, `PayrollPeriod`, `Pay`, `PayrollDetail`, cùng 2 thủ tục `sp_CalculateEmployeeKpiFromTasks` và `sp_CalculateVnPayroll`.
5. **Nhắn tin nội bộ (phần cuối):** `ChatConversation`, `ChatParticipant`, `ChatMessage`, `ChatAttachment`, `ChatMessageRead`.

## Cập nhật theo góp ý (tinh gọn bảng + View)

- **Ca làm việc:** thêm loại ca `ST_PT` (Part-time) và các ca mẫu: Hành chính 08:00–17:00, Ca sáng, Ca chiều, Ca đêm, Part-time Sáng/Chiều/Tối/Cuối tuần, Ca gãy Sáng–Chiều, Sáng–Tối, Chiều–Tối. Khung giờ chi tiết nằm trong `WorkShiftSegment`; bỏ `BreakStartTime`/`BreakEndTime` khỏi `WorkShift`.
- **Địa chỉ:** EmployeeAddress giữ AddressId, IdEmployee, AddressType, WardId, StreetAddress, IsPrimary, CreateTime và được bổ sung Ward2025Id.
- **Tinh gọn:** bỏ `ChatConversation.LastMessageAt` (lấy qua View). Có khối nâng cấp idempotent cho DB đã chạy bản trước; nếu `EmployeeAddress` cũ đã có dữ liệu thì script dừng và báo để chuyển đổi thủ công, tránh mất dữ liệu.
- **View tổng hợp:** `vw_EmployeeAddressDetail`, `vw_EmployeeProfile`, `vw_WorkShiftDetail`, `vw_AttendanceDetail`, `vw_TodoTaskDetail`, `vw_EmployeeKpiDetail`, `vw_PayrollSummary`, `vw_ChatMessageDetail` (kèm `GRANT SELECT` theo vai trò `db_hrm_*`).

## Thay đổi: Địa giới hành chính 2 cấp từ 01/07/2025

- VnProvince2025 chứa 34 Tỉnh/Thành phố; VnWard2025 chứa 3.321 Phường/Xã/Đặc khu (687 Phường, 2.621 Xã, 13 Đặc khu).
- Nguồn: https://provinces.open-api.vn/api/v2/?depth=2, lấy ngày 31/12/2026.
- VnProvince, VnDistrict, VnWard được giữ nguyên làm danh mục cũ. Địa chỉ cũ tiếp tục hiển thị theo tên cũ; script không tự chuyển đổi địa chỉ.
- Trong EmployeeAddress, địa chỉ mới dùng Ward2025Id và để WardId = NULL; địa chỉ cũ dùng WardId và để Ward2025Id = NULL.
- Nâng cấp: chạy Databases/HRM/HRM.sql trước khi chạy API và ứng dụng mới. Chỉ chạy lại Databases/HRM/TestData.sql trên môi trường kiểm thử nếu cần thêm địa chỉ mẫu mới; các địa chỉ mẫu cũ vẫn được giữ.
