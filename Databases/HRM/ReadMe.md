# Cơ sở dữ liệu HRM & UserManagement (Contellation)

Thư mục này chứa bộ script T-SQL thuần (tương thích **SQL Server 2019+**, 0 thư viện ngoài, có thể chạy lặp lại an toàn - *idempotent*) cho hệ thống **HRM** và **UserManagement** phục vụ tầng API và ứng dụng Contellation.

## Thứ tự khởi tạo khuyến nghị

1. Chạy `UserManagement.sql` để tạo cơ sở dữ liệu `[UserManagement]`, 7 vai trò gốc SQL Server (`db_hrm_*`), bảng tài khoản/phiên đăng nhập/RBAC, view đối chiếu metadata SQL Server và dữ liệu phân quyền mặc định.
2. Chạy `HRM.sql` để tạo cơ sở dữ liệu `[HRM]` với đầy đủ 5 phân hệ (giữ nguyên toàn bộ 19 bảng gốc đã nâng cấp kiểu dữ liệu/khóa ngoại + các bảng mở rộng), thủ tục tính KPI theo To-do Task và thủ tục tính lương chuẩn Việt Nam.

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

1. **Quản lý Nhân sự:** Thông tin cá nhân (CCCD, MST, BHXH, người phụ thuộc, ngân hàng), liên hệ (`EmployeeContact`), địa chỉ đa cấp (`EmployeeAddress`), bằng cấp (`Education`), chứng chỉ (`Catificate`), bảo hiểm & quyền lợi (`Insurance`, `EmployeeInsurance`, `CompanyPolicy`, `EmployeePolicy`), kinh nghiệm (`WorkHistory`), chức vụ – chức danh (`CompanyPosition`, `EmployeePosition`) và cây phòng ban (`Department`, `EmployeeDepartmentHistory`).
2. **Ca làm việc & Chấm công:** `ShiftType`, `WorkShift`, `EmployeeShiftSchedule`, `AttendanceLog`, `Timesheet`, `PublicHoliday`, `LeaveType`, `LeaveRequest`, `OvertimeRequest`.
3. **To-do Task theo cấp bậc / phòng ban:** `TodoTask`, `TodoTaskHistory`, `TodoTaskComment` với đúng 3 bước trạng thái bắt buộc (`Assigned` -> `Testing` -> `Completed`) và chấm điểm thang 10 (`Score10`) tự động quy đổi sang thang 5 sao (`StarRating` PERSISTED).
4. **Tính lương chuẩn Việt Nam & KPI tạm tính theo To-do Task:** `VnPayrollConfig`, `VnPitTaxBracket` (7 bậc lũy tiến 5%–35%), `EmployeeContract`, `EmployeeAllowance`, `EmployeeKpiSummary`, `PayrollPeriod`, `Pay`, `PayrollDetail`, cùng 2 thủ tục `sp_CalculateEmployeeKpiFromTasks` và `sp_CalculateVnPayroll`.
5. **Nhắn tin nội bộ (phần cuối):** `ChatConversation`, `ChatParticipant`, `ChatMessage`, `ChatAttachment`, `ChatMessageRead`.
