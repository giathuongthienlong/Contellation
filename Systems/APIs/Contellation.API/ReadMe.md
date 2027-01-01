# Contellation.API — HRM & UserManagement REST API

API quản trị nhân sự (HRM) và xác thực/phân quyền (UserManagement) viết thuần **.NET 6 BCL + ASP.NET Core** (0 thư viện NuGet ngoài mới), sử dụng trực tiếp:
- `Contellation.Genaral.Servers` (MS-TDS 7.4 thuần .NET, truy vấn tham số hóa 100%).
- `Contellation.Genaral.Validations` (`ClassValidator` kiểm tra toàn bộ DTO đầu vào).
- Mã hóa mật khẩu **PBKDF2-HMAC-SHA512** và **JWT HS256** thuần .NET BCL.

## Cấu hình trước khi chạy

Cập nhật `appsettings.Development.json` hoặc đặt biến môi trường / User Secrets:
- `HrmDatabases__Server`: địa chỉ SQL Server (vd: `GIALONG\GIALONG` hoặc `localhost,1433`).
- `HrmDatabases__UseWindowsAuthentication`: `true` (Windows Auth SSPI) hoặc `false` kèm `UserName` / `Password`.
- `HrmJwt__SecretKey`: khóa bí mật dài tối thiểu **32 ký tự** (không lưu khóa thật trong `appsettings.json`).

## Nhóm Endpoints chính

| Nhóm | Tiền tố | Endpoints tiêu biểu |
|---|---|---|
| Xác thực & SQL Roles | `/api/hrm/auth` | `POST /login`, `POST /refresh`, `POST /logout`, `GET /me/permissions`, `POST /users`, `POST /sync-sql-role` |
| Nhân sự & Địa chỉ VN | `/api/hrm` | `GET/POST /employees`, `GET/PUT/DELETE /employees/{id}`, `GET/POST /employees/{id}/addresses`, `GET /locations/2025/provinces`, `GET /locations/2025/wards?provinceId=...`, endpoint cũ (Obsolete) `GET /locations/provinces|districts|wards`, `GET /departments`, `GET /positions` |
| Ca làm việc & Chấm công | `/api/hrm` | `GET /shifts/types`, `GET /shifts`, `POST /schedules`, `POST /attendance/check-in|check-out`, `GET /attendance`, `POST /leaves`, `POST /overtimes` |
| To-do Task (3 bước + 5★) | `/api/hrm/tasks` | `GET/POST /tasks`, `POST /{taskId}/stage`, `POST /{taskId}/evaluate`, `POST /{taskId}/comments` |
| Lương VN & KPI | `/api/hrm` | `GET/POST /periods`, `POST /kpi/calculate`, `GET /kpi`, `POST /payroll/calculate`, `GET /payroll` |
| Nhắn tin nội bộ | `/api/hrm/chat` | `GET/POST /conversations`, `GET/POST /conversations/{id}/messages`, `POST /conversations/{id}/read` |
