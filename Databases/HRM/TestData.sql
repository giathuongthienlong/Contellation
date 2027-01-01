-- ============================================================================
-- Thêm mới: Bộ dữ liệu mẫu (TestData.sql) cho hệ thống Contellation HRM & UserManagement
-- Tương thích: SQL Server 2019+ | Chạy lặp lại an toàn (Idempotent)
-- Thứ tự chạy: 1) UserManagement.sql  ->  2) HRM.sql  ->  3) TestData.sql
-- Mục đích: Bổ sung đầy đủ dữ liệu đa công ty (CMP_A, CMP_AB, CMP_AC) cho toàn bộ
--           màn hình 01.x, 02.x, 03.x và các phân hệ lương, KPI, vi phạm, tài sản, đào tạo.
-- ============================================================================

SET NOCOUNT ON;
GO

/* ============================================================================
   PHẦN 1: DỮ LIỆU TÀI KHOẢN & PHÂN QUYỀN [UserManagement]
   ============================================================================ */
USE [UserManagement];
GO

-- Cập nhật thông tin mô tả công ty mẫu nếu còn trống để hiển thị đẹp trên Sơ đồ tổ chức.
UPDATE [dbo].[Company]
SET [TaxCode] = N'0109876543', [Address] = N'Tầng 18, Tòa nhà Contellation, Quận 1, TP. Hồ Chí Minh'
WHERE [Id] = 'CMP_A' AND [TaxCode] IS NULL;

UPDATE [dbo].[Company]
SET [TaxCode] = N'0109876543-001', [Address] = N'Tầng 12, Khu Công nghệ cao, TP. Thủ Đức, TP. Hồ Chí Minh'
WHERE [Id] = 'CMP_AB' AND [TaxCode] IS NULL;

UPDATE [dbo].[Company]
SET [TaxCode] = N'0109876543-002', [Address] = N'Số 88 Đường Nguyễn Văn Linh, Quận Hải Châu, TP. Đà Nẵng'
WHERE [Id] = 'CMP_AC' AND [TaxCode] IS NULL;
GO

-- Thêm mới: Tài khoản mẫu [hr_a] (ROL_HRM, CMP_A, nhân sự NVA002)
-- Sửa: Không tạo tài khoản mẫu nếu Username, UserId, Email hoặc mã nhân sự liên kết đã thuộc tài khoản khác, tránh lỗi UNIQUE.
IF NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [Username] = N'hr_a')
   AND NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [UserId] = 'a0000000-0000-4000-8000-000000000011')
   AND NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [Email] = N'hr.a@contellation.vn' AND [IsDeleted] = 0)
   AND NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [EmployeeId] = 'NVA002' AND [IsDeleted] = 0)
BEGIN
    INSERT INTO [dbo].[Users] ([UserId], [Username], [Email], [EmployeeId], [PasswordHash], [PasswordSalt], [PasswordAlgorithm], [PasswordIterations], [IsActive])
    VALUES ('a0000000-0000-4000-8000-000000000011', N'hr_a', N'hr.a@contellation.vn', 'NVA002', 0x0A3AD54AD2A6C99F837D57DC8F2E756C26482ED8ECCC5A6477EE5118E373A4C2EEF3468CAE07F2199013CCA6890C1DFDC30609ED2FE84733668291D4C80B1625, 0xF1C8FCFBC775243535AD9243AD88DADE1EC752FF2506A9C81E4AE019608705BC, N'PBKDF2-HMAC-SHA512', 100000, 1);
END
IF NOT EXISTS (SELECT 1 FROM [dbo].[UserRoles] WHERE [UserId] = 'a0000000-0000-4000-8000-000000000011' AND [RoleId] = 'ROL_HRM')
   AND EXISTS (SELECT 1 FROM [dbo].[Users] u WHERE u.[UserId] = 'a0000000-0000-4000-8000-000000000011' AND u.[Username] = N'hr_a') -- Sửa: Chỉ gán quyền khi đúng tài khoản mẫu đã được tạo, tránh lỗi khóa ngoại nếu UserId thuộc tài khoản khác.
    INSERT INTO [dbo].[UserRoles] ([UserId], [RoleId]) VALUES ('a0000000-0000-4000-8000-000000000011', 'ROL_HRM');
IF NOT EXISTS (SELECT 1 FROM [dbo].[UserCompanyAccess] WHERE [UserId] = 'a0000000-0000-4000-8000-000000000011' AND [CompanyId] = 'CMP_A')
   AND EXISTS (SELECT 1 FROM [dbo].[Users] u WHERE u.[UserId] = 'a0000000-0000-4000-8000-000000000011' AND u.[Username] = N'hr_a') -- Sửa: Chỉ gán quyền khi đúng tài khoản mẫu đã được tạo, tránh lỗi khóa ngoại nếu UserId thuộc tài khoản khác.
    INSERT INTO [dbo].[UserCompanyAccess] ([UserId], [CompanyId], [AccessScope], [IsDefault]) VALUES ('a0000000-0000-4000-8000-000000000011', 'CMP_A', 'IncludeSubsidiaries', 1);
IF NOT EXISTS (SELECT 1 FROM [dbo].[UserModuleAccess] WHERE [UserId] = 'a0000000-0000-4000-8000-000000000011' AND [ModuleId] = 'MOD_HRM' AND ([CompanyId] = 'CMP_A' OR [CompanyId] IS NULL))
   AND EXISTS (SELECT 1 FROM [dbo].[Users] u WHERE u.[UserId] = 'a0000000-0000-4000-8000-000000000011' AND u.[Username] = N'hr_a') -- Sửa: Chỉ gán quyền khi đúng tài khoản mẫu đã được tạo, tránh lỗi khóa ngoại nếu UserId thuộc tài khoản khác.
    INSERT INTO [dbo].[UserModuleAccess] ([UserId], [ModuleId], [CompanyId], [Effect]) VALUES ('a0000000-0000-4000-8000-000000000011', 'MOD_HRM', 'CMP_A', 'Allow');
IF NOT EXISTS (SELECT 1 FROM [dbo].[UserModuleAccess] WHERE [UserId] = 'a0000000-0000-4000-8000-000000000011' AND [ModuleId] = 'MOD_CRM' AND ([CompanyId] = 'CMP_A' OR [CompanyId] IS NULL))
   AND EXISTS (SELECT 1 FROM [dbo].[Users] u WHERE u.[UserId] = 'a0000000-0000-4000-8000-000000000011' AND u.[Username] = N'hr_a') -- Sửa: Chỉ gán quyền khi đúng tài khoản mẫu đã được tạo, tránh lỗi khóa ngoại nếu UserId thuộc tài khoản khác.
    INSERT INTO [dbo].[UserModuleAccess] ([UserId], [ModuleId], [CompanyId], [Effect]) VALUES ('a0000000-0000-4000-8000-000000000011', 'MOD_CRM', 'CMP_A', 'Allow');
GO

-- Thêm mới: Tài khoản mẫu [payroll_a] (ROL_PAY, CMP_A, nhân sự NVA003)
-- Sửa: Không tạo tài khoản mẫu nếu Username, UserId, Email hoặc mã nhân sự liên kết đã thuộc tài khoản khác, tránh lỗi UNIQUE.
IF NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [Username] = N'payroll_a')
   AND NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [UserId] = 'a0000000-0000-4000-8000-000000000012')
   AND NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [Email] = N'payroll.a@contellation.vn' AND [IsDeleted] = 0)
   AND NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [EmployeeId] = 'NVA003' AND [IsDeleted] = 0)
BEGIN
    INSERT INTO [dbo].[Users] ([UserId], [Username], [Email], [EmployeeId], [PasswordHash], [PasswordSalt], [PasswordAlgorithm], [PasswordIterations], [IsActive])
    VALUES ('a0000000-0000-4000-8000-000000000012', N'payroll_a', N'payroll.a@contellation.vn', 'NVA003', 0xFC6B7F253614C200C2F3ADEEEF216B75097B17867E425D431E55C5FFF024D20DC30131E0B5EDF87FD79788AB387439E5130CA1E6E830A8E514576566DE462CE0, 0xF305CAFFE1D47BD06F5E31492DED464398249A13EEEACCCBEE502A5E6FB0962C, N'PBKDF2-HMAC-SHA512', 100000, 1);
END
IF NOT EXISTS (SELECT 1 FROM [dbo].[UserRoles] WHERE [UserId] = 'a0000000-0000-4000-8000-000000000012' AND [RoleId] = 'ROL_PAY')
   AND EXISTS (SELECT 1 FROM [dbo].[Users] u WHERE u.[UserId] = 'a0000000-0000-4000-8000-000000000012' AND u.[Username] = N'payroll_a') -- Sửa: Chỉ gán quyền khi đúng tài khoản mẫu đã được tạo, tránh lỗi khóa ngoại nếu UserId thuộc tài khoản khác.
    INSERT INTO [dbo].[UserRoles] ([UserId], [RoleId]) VALUES ('a0000000-0000-4000-8000-000000000012', 'ROL_PAY');
IF NOT EXISTS (SELECT 1 FROM [dbo].[UserCompanyAccess] WHERE [UserId] = 'a0000000-0000-4000-8000-000000000012' AND [CompanyId] = 'CMP_A')
   AND EXISTS (SELECT 1 FROM [dbo].[Users] u WHERE u.[UserId] = 'a0000000-0000-4000-8000-000000000012' AND u.[Username] = N'payroll_a') -- Sửa: Chỉ gán quyền khi đúng tài khoản mẫu đã được tạo, tránh lỗi khóa ngoại nếu UserId thuộc tài khoản khác.
    INSERT INTO [dbo].[UserCompanyAccess] ([UserId], [CompanyId], [AccessScope], [IsDefault]) VALUES ('a0000000-0000-4000-8000-000000000012', 'CMP_A', 'IncludeSubsidiaries', 1);
IF NOT EXISTS (SELECT 1 FROM [dbo].[UserModuleAccess] WHERE [UserId] = 'a0000000-0000-4000-8000-000000000012' AND [ModuleId] = 'MOD_HRM' AND ([CompanyId] = 'CMP_A' OR [CompanyId] IS NULL))
   AND EXISTS (SELECT 1 FROM [dbo].[Users] u WHERE u.[UserId] = 'a0000000-0000-4000-8000-000000000012' AND u.[Username] = N'payroll_a') -- Sửa: Chỉ gán quyền khi đúng tài khoản mẫu đã được tạo, tránh lỗi khóa ngoại nếu UserId thuộc tài khoản khác.
    INSERT INTO [dbo].[UserModuleAccess] ([UserId], [ModuleId], [CompanyId], [Effect]) VALUES ('a0000000-0000-4000-8000-000000000012', 'MOD_HRM', 'CMP_A', 'Allow');
GO

-- Thêm mới: Tài khoản mẫu [auditor_a] (ROL_AUD, CMP_A, nhân sự NVA005)
-- Sửa: Không tạo tài khoản mẫu nếu Username, UserId, Email hoặc mã nhân sự liên kết đã thuộc tài khoản khác, tránh lỗi UNIQUE.
IF NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [Username] = N'auditor_a')
   AND NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [UserId] = 'a0000000-0000-4000-8000-000000000013')
   AND NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [Email] = N'auditor.a@contellation.vn' AND [IsDeleted] = 0)
   AND NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [EmployeeId] = 'NVA005' AND [IsDeleted] = 0)
BEGIN
    INSERT INTO [dbo].[Users] ([UserId], [Username], [Email], [EmployeeId], [PasswordHash], [PasswordSalt], [PasswordAlgorithm], [PasswordIterations], [IsActive])
    VALUES ('a0000000-0000-4000-8000-000000000013', N'auditor_a', N'auditor.a@contellation.vn', 'NVA005', 0x1AAB5A289DE2224DF54D9BB19EA93829700587EED8138B8C58F53B547941438DF9D2E4A9854231B57FE2CE832577E145EFBAA570561ADFC0C157A087EB556510, 0x8271B78D8A85CA61AFE2A84F942B6E8866741E716CF6F819B49A26CF10774A0E, N'PBKDF2-HMAC-SHA512', 100000, 1);
END
IF NOT EXISTS (SELECT 1 FROM [dbo].[UserRoles] WHERE [UserId] = 'a0000000-0000-4000-8000-000000000013' AND [RoleId] = 'ROL_AUD')
   AND EXISTS (SELECT 1 FROM [dbo].[Users] u WHERE u.[UserId] = 'a0000000-0000-4000-8000-000000000013' AND u.[Username] = N'auditor_a') -- Sửa: Chỉ gán quyền khi đúng tài khoản mẫu đã được tạo, tránh lỗi khóa ngoại nếu UserId thuộc tài khoản khác.
    INSERT INTO [dbo].[UserRoles] ([UserId], [RoleId]) VALUES ('a0000000-0000-4000-8000-000000000013', 'ROL_AUD');
IF NOT EXISTS (SELECT 1 FROM [dbo].[UserCompanyAccess] WHERE [UserId] = 'a0000000-0000-4000-8000-000000000013' AND [CompanyId] = 'CMP_A')
   AND EXISTS (SELECT 1 FROM [dbo].[Users] u WHERE u.[UserId] = 'a0000000-0000-4000-8000-000000000013' AND u.[Username] = N'auditor_a') -- Sửa: Chỉ gán quyền khi đúng tài khoản mẫu đã được tạo, tránh lỗi khóa ngoại nếu UserId thuộc tài khoản khác.
    INSERT INTO [dbo].[UserCompanyAccess] ([UserId], [CompanyId], [AccessScope], [IsDefault]) VALUES ('a0000000-0000-4000-8000-000000000013', 'CMP_A', 'IncludeSubsidiaries', 1);
IF NOT EXISTS (SELECT 1 FROM [dbo].[UserModuleAccess] WHERE [UserId] = 'a0000000-0000-4000-8000-000000000013' AND [ModuleId] = 'MOD_HRM' AND ([CompanyId] = 'CMP_A' OR [CompanyId] IS NULL))
   AND EXISTS (SELECT 1 FROM [dbo].[Users] u WHERE u.[UserId] = 'a0000000-0000-4000-8000-000000000013' AND u.[Username] = N'auditor_a') -- Sửa: Chỉ gán quyền khi đúng tài khoản mẫu đã được tạo, tránh lỗi khóa ngoại nếu UserId thuộc tài khoản khác.
    INSERT INTO [dbo].[UserModuleAccess] ([UserId], [ModuleId], [CompanyId], [Effect]) VALUES ('a0000000-0000-4000-8000-000000000013', 'MOD_HRM', 'CMP_A', 'Allow');
GO

-- Thêm mới: Tài khoản mẫu [manager_ab] (ROL_DPM, CMP_AB, nhân sự NVAB001)
-- Sửa: Không tạo tài khoản mẫu nếu Username, UserId, Email hoặc mã nhân sự liên kết đã thuộc tài khoản khác, tránh lỗi UNIQUE.
IF NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [Username] = N'manager_ab')
   AND NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [UserId] = 'a0000000-0000-4000-8000-000000000014')
   AND NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [Email] = N'manager.ab@contellation.vn' AND [IsDeleted] = 0)
   AND NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [EmployeeId] = 'NVAB001' AND [IsDeleted] = 0)
BEGIN
    INSERT INTO [dbo].[Users] ([UserId], [Username], [Email], [EmployeeId], [PasswordHash], [PasswordSalt], [PasswordAlgorithm], [PasswordIterations], [IsActive])
    VALUES ('a0000000-0000-4000-8000-000000000014', N'manager_ab', N'manager.ab@contellation.vn', 'NVAB001', 0x32C16B1AC2740AE36C54187797E64F21AA0DED38631FC7F5A8EC55DC33034B3802E5B58E9AC7FAB5A1B91C1A3D9F6A12CDF6A412D4DC64D6E1FED960F76752E5, 0x11C9906D6DC948CF731F2FE997786F97ECE89EBC4DFD3F8323609347AE03278E, N'PBKDF2-HMAC-SHA512', 100000, 1);
END
IF NOT EXISTS (SELECT 1 FROM [dbo].[UserRoles] WHERE [UserId] = 'a0000000-0000-4000-8000-000000000014' AND [RoleId] = 'ROL_DPM')
   AND EXISTS (SELECT 1 FROM [dbo].[Users] u WHERE u.[UserId] = 'a0000000-0000-4000-8000-000000000014' AND u.[Username] = N'manager_ab') -- Sửa: Chỉ gán quyền khi đúng tài khoản mẫu đã được tạo, tránh lỗi khóa ngoại nếu UserId thuộc tài khoản khác.
    INSERT INTO [dbo].[UserRoles] ([UserId], [RoleId]) VALUES ('a0000000-0000-4000-8000-000000000014', 'ROL_DPM');
IF NOT EXISTS (SELECT 1 FROM [dbo].[UserCompanyAccess] WHERE [UserId] = 'a0000000-0000-4000-8000-000000000014' AND [CompanyId] = 'CMP_AB')
   AND EXISTS (SELECT 1 FROM [dbo].[Users] u WHERE u.[UserId] = 'a0000000-0000-4000-8000-000000000014' AND u.[Username] = N'manager_ab') -- Sửa: Chỉ gán quyền khi đúng tài khoản mẫu đã được tạo, tránh lỗi khóa ngoại nếu UserId thuộc tài khoản khác.
    INSERT INTO [dbo].[UserCompanyAccess] ([UserId], [CompanyId], [AccessScope], [IsDefault]) VALUES ('a0000000-0000-4000-8000-000000000014', 'CMP_AB', 'Self', 1);
IF NOT EXISTS (SELECT 1 FROM [dbo].[UserModuleAccess] WHERE [UserId] = 'a0000000-0000-4000-8000-000000000014' AND [ModuleId] = 'MOD_HRM' AND ([CompanyId] = 'CMP_AB' OR [CompanyId] IS NULL))
   AND EXISTS (SELECT 1 FROM [dbo].[Users] u WHERE u.[UserId] = 'a0000000-0000-4000-8000-000000000014' AND u.[Username] = N'manager_ab') -- Sửa: Chỉ gán quyền khi đúng tài khoản mẫu đã được tạo, tránh lỗi khóa ngoại nếu UserId thuộc tài khoản khác.
    INSERT INTO [dbo].[UserModuleAccess] ([UserId], [ModuleId], [CompanyId], [Effect]) VALUES ('a0000000-0000-4000-8000-000000000014', 'MOD_HRM', 'CMP_AB', 'Allow');
IF NOT EXISTS (SELECT 1 FROM [dbo].[UserModuleAccess] WHERE [UserId] = 'a0000000-0000-4000-8000-000000000014' AND [ModuleId] = 'MOD_CRM' AND ([CompanyId] = 'CMP_AB' OR [CompanyId] IS NULL))
   AND EXISTS (SELECT 1 FROM [dbo].[Users] u WHERE u.[UserId] = 'a0000000-0000-4000-8000-000000000014' AND u.[Username] = N'manager_ab') -- Sửa: Chỉ gán quyền khi đúng tài khoản mẫu đã được tạo, tránh lỗi khóa ngoại nếu UserId thuộc tài khoản khác.
    INSERT INTO [dbo].[UserModuleAccess] ([UserId], [ModuleId], [CompanyId], [Effect]) VALUES ('a0000000-0000-4000-8000-000000000014', 'MOD_CRM', 'CMP_AB', 'Allow');
GO

-- Thêm mới: Tài khoản mẫu [lead_ab] (ROL_TLD, CMP_AB, nhân sự NVAB002)
-- Sửa: Không tạo tài khoản mẫu nếu Username, UserId, Email hoặc mã nhân sự liên kết đã thuộc tài khoản khác, tránh lỗi UNIQUE.
IF NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [Username] = N'lead_ab')
   AND NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [UserId] = 'a0000000-0000-4000-8000-000000000015')
   AND NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [Email] = N'lead.ab@contellation.vn' AND [IsDeleted] = 0)
   AND NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [EmployeeId] = 'NVAB002' AND [IsDeleted] = 0)
BEGIN
    INSERT INTO [dbo].[Users] ([UserId], [Username], [Email], [EmployeeId], [PasswordHash], [PasswordSalt], [PasswordAlgorithm], [PasswordIterations], [IsActive])
    VALUES ('a0000000-0000-4000-8000-000000000015', N'lead_ab', N'lead.ab@contellation.vn', 'NVAB002', 0x856B70B1D17B8A1872C4244B1D96E2C30B73021240ACF23944B7AC771F7987C9B7460F33086EF7C2B02F4EC2125DD4D568F74057F450A48D2CBDFFBA227C4557, 0x029416252DAEAF67FB8912F202000F0C7E3AF2316FE48504EB0ADED7AB75E96D, N'PBKDF2-HMAC-SHA512', 100000, 1);
END
IF NOT EXISTS (SELECT 1 FROM [dbo].[UserRoles] WHERE [UserId] = 'a0000000-0000-4000-8000-000000000015' AND [RoleId] = 'ROL_TLD')
   AND EXISTS (SELECT 1 FROM [dbo].[Users] u WHERE u.[UserId] = 'a0000000-0000-4000-8000-000000000015' AND u.[Username] = N'lead_ab') -- Sửa: Chỉ gán quyền khi đúng tài khoản mẫu đã được tạo, tránh lỗi khóa ngoại nếu UserId thuộc tài khoản khác.
    INSERT INTO [dbo].[UserRoles] ([UserId], [RoleId]) VALUES ('a0000000-0000-4000-8000-000000000015', 'ROL_TLD');
IF NOT EXISTS (SELECT 1 FROM [dbo].[UserCompanyAccess] WHERE [UserId] = 'a0000000-0000-4000-8000-000000000015' AND [CompanyId] = 'CMP_AB')
   AND EXISTS (SELECT 1 FROM [dbo].[Users] u WHERE u.[UserId] = 'a0000000-0000-4000-8000-000000000015' AND u.[Username] = N'lead_ab') -- Sửa: Chỉ gán quyền khi đúng tài khoản mẫu đã được tạo, tránh lỗi khóa ngoại nếu UserId thuộc tài khoản khác.
    INSERT INTO [dbo].[UserCompanyAccess] ([UserId], [CompanyId], [AccessScope], [IsDefault]) VALUES ('a0000000-0000-4000-8000-000000000015', 'CMP_AB', 'Self', 1);
IF NOT EXISTS (SELECT 1 FROM [dbo].[UserModuleAccess] WHERE [UserId] = 'a0000000-0000-4000-8000-000000000015' AND [ModuleId] = 'MOD_HRM' AND ([CompanyId] = 'CMP_AB' OR [CompanyId] IS NULL))
   AND EXISTS (SELECT 1 FROM [dbo].[Users] u WHERE u.[UserId] = 'a0000000-0000-4000-8000-000000000015' AND u.[Username] = N'lead_ab') -- Sửa: Chỉ gán quyền khi đúng tài khoản mẫu đã được tạo, tránh lỗi khóa ngoại nếu UserId thuộc tài khoản khác.
    INSERT INTO [dbo].[UserModuleAccess] ([UserId], [ModuleId], [CompanyId], [Effect]) VALUES ('a0000000-0000-4000-8000-000000000015', 'MOD_HRM', 'CMP_AB', 'Allow');
GO

-- Thêm mới: Tài khoản mẫu [manager_ac] (ROL_DPM, CMP_AC, nhân sự NVAC001)
-- Sửa: Không tạo tài khoản mẫu nếu Username, UserId, Email hoặc mã nhân sự liên kết đã thuộc tài khoản khác, tránh lỗi UNIQUE.
IF NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [Username] = N'manager_ac')
   AND NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [UserId] = 'a0000000-0000-4000-8000-000000000016')
   AND NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [Email] = N'manager.ac@contellation.vn' AND [IsDeleted] = 0)
   AND NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [EmployeeId] = 'NVAC001' AND [IsDeleted] = 0)
BEGIN
    INSERT INTO [dbo].[Users] ([UserId], [Username], [Email], [EmployeeId], [PasswordHash], [PasswordSalt], [PasswordAlgorithm], [PasswordIterations], [IsActive])
    VALUES ('a0000000-0000-4000-8000-000000000016', N'manager_ac', N'manager.ac@contellation.vn', 'NVAC001', 0x5D7182532AD67C6D744C3F289E729F231FA9996B41EC999AB4632FE9247F910F755B2A2D211CB431A567EE89F2E985FDC0595D9943A6485EC38BDC4889386D17, 0xA42D1469CB0DBDAEB6E5DC067A8D98F6C243805BC06EA86997D8BC45DEE47764, N'PBKDF2-HMAC-SHA512', 100000, 1);
END
IF NOT EXISTS (SELECT 1 FROM [dbo].[UserRoles] WHERE [UserId] = 'a0000000-0000-4000-8000-000000000016' AND [RoleId] = 'ROL_DPM')
   AND EXISTS (SELECT 1 FROM [dbo].[Users] u WHERE u.[UserId] = 'a0000000-0000-4000-8000-000000000016' AND u.[Username] = N'manager_ac') -- Sửa: Chỉ gán quyền khi đúng tài khoản mẫu đã được tạo, tránh lỗi khóa ngoại nếu UserId thuộc tài khoản khác.
    INSERT INTO [dbo].[UserRoles] ([UserId], [RoleId]) VALUES ('a0000000-0000-4000-8000-000000000016', 'ROL_DPM');
IF NOT EXISTS (SELECT 1 FROM [dbo].[UserCompanyAccess] WHERE [UserId] = 'a0000000-0000-4000-8000-000000000016' AND [CompanyId] = 'CMP_AC')
   AND EXISTS (SELECT 1 FROM [dbo].[Users] u WHERE u.[UserId] = 'a0000000-0000-4000-8000-000000000016' AND u.[Username] = N'manager_ac') -- Sửa: Chỉ gán quyền khi đúng tài khoản mẫu đã được tạo, tránh lỗi khóa ngoại nếu UserId thuộc tài khoản khác.
    INSERT INTO [dbo].[UserCompanyAccess] ([UserId], [CompanyId], [AccessScope], [IsDefault]) VALUES ('a0000000-0000-4000-8000-000000000016', 'CMP_AC', 'Self', 1);
IF NOT EXISTS (SELECT 1 FROM [dbo].[UserModuleAccess] WHERE [UserId] = 'a0000000-0000-4000-8000-000000000016' AND [ModuleId] = 'MOD_HRM' AND ([CompanyId] = 'CMP_AC' OR [CompanyId] IS NULL))
   AND EXISTS (SELECT 1 FROM [dbo].[Users] u WHERE u.[UserId] = 'a0000000-0000-4000-8000-000000000016' AND u.[Username] = N'manager_ac') -- Sửa: Chỉ gán quyền khi đúng tài khoản mẫu đã được tạo, tránh lỗi khóa ngoại nếu UserId thuộc tài khoản khác.
    INSERT INTO [dbo].[UserModuleAccess] ([UserId], [ModuleId], [CompanyId], [Effect]) VALUES ('a0000000-0000-4000-8000-000000000016', 'MOD_HRM', 'CMP_AC', 'Allow');
GO

-- Thêm mới: Tài khoản mẫu [nv_ac] (ROL_EMP, CMP_AC, nhân sự NVAC002)
-- Sửa: Không tạo tài khoản mẫu nếu Username, UserId, Email hoặc mã nhân sự liên kết đã thuộc tài khoản khác, tránh lỗi UNIQUE.
IF NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [Username] = N'nv_ac')
   AND NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [UserId] = 'a0000000-0000-4000-8000-000000000017')
   AND NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [Email] = N'nv.ac@contellation.vn' AND [IsDeleted] = 0)
   AND NOT EXISTS (SELECT 1 FROM [dbo].[Users] WHERE [EmployeeId] = 'NVAC002' AND [IsDeleted] = 0)
BEGIN
    INSERT INTO [dbo].[Users] ([UserId], [Username], [Email], [EmployeeId], [PasswordHash], [PasswordSalt], [PasswordAlgorithm], [PasswordIterations], [IsActive])
    VALUES ('a0000000-0000-4000-8000-000000000017', N'nv_ac', N'nv.ac@contellation.vn', 'NVAC002', 0xDD4E2B3A737FFF5F85F894CACB27B6F89F376430F60A791536E9C6612B3650A6F94FCE3B70AF08004A4AA5CD59ADF8D7B127FFE1B3A30E10C8B9B71710C258AC, 0x3C9C7CE7E357223100CA57EA02346C5831AC6D79455C27B304DCACF11AC05193, N'PBKDF2-HMAC-SHA512', 100000, 1);
END
IF NOT EXISTS (SELECT 1 FROM [dbo].[UserRoles] WHERE [UserId] = 'a0000000-0000-4000-8000-000000000017' AND [RoleId] = 'ROL_EMP')
   AND EXISTS (SELECT 1 FROM [dbo].[Users] u WHERE u.[UserId] = 'a0000000-0000-4000-8000-000000000017' AND u.[Username] = N'nv_ac') -- Sửa: Chỉ gán quyền khi đúng tài khoản mẫu đã được tạo, tránh lỗi khóa ngoại nếu UserId thuộc tài khoản khác.
    INSERT INTO [dbo].[UserRoles] ([UserId], [RoleId]) VALUES ('a0000000-0000-4000-8000-000000000017', 'ROL_EMP');
IF NOT EXISTS (SELECT 1 FROM [dbo].[UserCompanyAccess] WHERE [UserId] = 'a0000000-0000-4000-8000-000000000017' AND [CompanyId] = 'CMP_AC')
   AND EXISTS (SELECT 1 FROM [dbo].[Users] u WHERE u.[UserId] = 'a0000000-0000-4000-8000-000000000017' AND u.[Username] = N'nv_ac') -- Sửa: Chỉ gán quyền khi đúng tài khoản mẫu đã được tạo, tránh lỗi khóa ngoại nếu UserId thuộc tài khoản khác.
    INSERT INTO [dbo].[UserCompanyAccess] ([UserId], [CompanyId], [AccessScope], [IsDefault]) VALUES ('a0000000-0000-4000-8000-000000000017', 'CMP_AC', 'Self', 1);
IF NOT EXISTS (SELECT 1 FROM [dbo].[UserModuleAccess] WHERE [UserId] = 'a0000000-0000-4000-8000-000000000017' AND [ModuleId] = 'MOD_HRM' AND ([CompanyId] = 'CMP_AC' OR [CompanyId] IS NULL))
   AND EXISTS (SELECT 1 FROM [dbo].[Users] u WHERE u.[UserId] = 'a0000000-0000-4000-8000-000000000017' AND u.[Username] = N'nv_ac') -- Sửa: Chỉ gán quyền khi đúng tài khoản mẫu đã được tạo, tránh lỗi khóa ngoại nếu UserId thuộc tài khoản khác.
    INSERT INTO [dbo].[UserModuleAccess] ([UserId], [ModuleId], [CompanyId], [Effect]) VALUES ('a0000000-0000-4000-8000-000000000017', 'MOD_HRM', 'CMP_AC', 'Allow');
GO

/* ============================================================================
   PHẦN 2: DỮ LIỆU NGHIỆP VỤ ĐA CÔNG TY [HRM]
   ============================================================================ */
USE [HRM];
GO

-- 2.1. Phòng ban (Department — Id VARCHAR(10)) cho CMP_A, CMP_AB, CMP_AC
;WITH SrcDept AS (
    SELECT 'PB_A_BGD'  AS Id, 'A-BGD'  AS Code, N'Ban Giám đốc Tập đoàn'         AS Name, NULL       AS ParentId, 1 AS Lvl, N'Điều hành chung Tổng Công ty A'        AS Descr, 'CMP_A'  AS Cmp
    UNION ALL SELECT 'PB_A_HCNS', 'A-HCNS', N'Phòng Hành chính - Nhân sự',       'PB_A_BGD',  2, N'Quản trị nhân sự, tuyển dụng và hành chính', 'CMP_A'
    UNION ALL SELECT 'PB_A_TCKT', 'A-TCKT', N'Phòng Tài chính - Kế toán',        'PB_A_BGD',  2, N'Quản trị tài chính, kế toán và lương thưởng', 'CMP_A'
    UNION ALL SELECT 'PB_A_IT',   'A-IT',   N'Phòng Công nghệ thông tin',        'PB_A_BGD',  2, N'Hạ tầng và hệ thống nội bộ Tập đoàn',        'CMP_A'
    UNION ALL SELECT 'PB_AB_BGD', 'AB-BGD', N'Ban Giám đốc Công ty AB',          NULL,        1, N'Điều hành khối Công nghệ & Sản phẩm',        'CMP_AB'
    UNION ALL SELECT 'PB_AB_DEV', 'AB-DEV', N'Phòng Phát triển Phần mềm',        'PB_AB_BGD', 2, N'Phát triển sản phẩm phần mềm .NET/WPF',      'CMP_AB'
    UNION ALL SELECT 'PB_AB_QA',  'AB-QA',  N'Phòng Kiểm thử & Đảm bảo chất lượng','PB_AB_BGD',2, N'Kiểm thử tự động và quản lý chất lượng',     'CMP_AB'
    UNION ALL SELECT 'PB_AB_SAL', 'AB-SAL', N'Phòng Kinh doanh Công nghệ',       'PB_AB_BGD', 2, N'Tư vấn giải pháp và phát triển khách hàng',  'CMP_AB'
    UNION ALL SELECT 'PB_AC_BGD', 'AC-BGD', N'Ban Giám đốc Công ty AC',          NULL,        1, N'Điều hành khối Vận hành & Thương mại',       'CMP_AC'
    UNION ALL SELECT 'PB_AC_OPS', 'AC-OPS', N'Phòng Vận hành & Giao nhận',       'PB_AC_BGD', 2, N'Điều phối vận hành và dịch vụ khách hàng',   'CMP_AC'
    UNION ALL SELECT 'PB_AC_MKT', 'AC-MKT', N'Phòng Marketing & CSKH',           'PB_AC_BGD', 2, N'Truyền thông thương hiệu và chăm sóc KH',    'CMP_AC'
)
INSERT INTO [dbo].[Department] ([Id], [DepartmentCode], [DisplayName], [ParentDepartmentId], [HierarchyLevel], [Description], [CompanyId], [IsDeleted])
SELECT s.Id, s.Code, s.Name, s.ParentId, s.Lvl, s.Descr, s.Cmp, 0
FROM SrcDept s
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[Department] d WHERE d.[Id] = s.Id);
GO

-- 2.2. Chức vụ / Chức danh (CompanyPosition — Id VARCHAR(10))
;WITH SrcPos AS (
    SELECT 'CV_A_GD'  AS Id, N'Tổng Giám đốc'           AS Name, N'Chief Executive Officer' AS Title, 1 AS Lvl, NULL      AS ParentId, 'CMP_A'  AS Cmp
    UNION ALL SELECT 'CV_A_TP',  N'Trưởng phòng',           N'Department Manager',       2, 'CV_A_GD',  'CMP_A'
    UNION ALL SELECT 'CV_A_CV',  N'Chuyên viên',            N'Senior Specialist',        4, 'CV_A_TP',  'CMP_A'
    UNION ALL SELECT 'CV_A_NV',  N'Nhân viên',              N'Staff',                    5, 'CV_A_CV',  'CMP_A'
    UNION ALL SELECT 'CV_AB_GD', N'Giám đốc Công ty AB',    N'Managing Director AB',     1, NULL,       'CMP_AB'
    UNION ALL SELECT 'CV_AB_TP', N'Trưởng phòng Kỹ thuật',  N'Engineering Manager',      2, 'CV_AB_GD', 'CMP_AB'
    UNION ALL SELECT 'CV_AB_TL', N'Trưởng nhóm',            N'Tech / QA Lead',           3, 'CV_AB_TP', 'CMP_AB'
    UNION ALL SELECT 'CV_AB_DV', N'Kỹ sư Phần mềm',         N'Software Engineer',        4, 'CV_AB_TL', 'CMP_AB'
    UNION ALL SELECT 'CV_AB_SL', N'Chuyên viên Kinh doanh', N'Account Executive',        4, 'CV_AB_TP', 'CMP_AB'
    UNION ALL SELECT 'CV_AC_GD', N'Giám đốc Công ty AC',    N'Managing Director AC',     1, NULL,       'CMP_AC'
    UNION ALL SELECT 'CV_AC_TP', N'Trưởng phòng Vận hành',  N'Operations Manager',       2, 'CV_AC_GD', 'CMP_AC'
    UNION ALL SELECT 'CV_AC_NV', N'Chuyên viên Vận hành',   N'Operations Specialist',    4, 'CV_AC_TP', 'CMP_AC'
)
INSERT INTO [dbo].[CompanyPosition] ([Id], [DisplayName], [JobTitle], [HierarchyLevel], [ParentPositionId], [CompanyId], [IsDeleted])
SELECT s.Id, s.Name, s.Title, s.Lvl, s.ParentId, s.Cmp, 0
FROM SrcPos s
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[CompanyPosition] p WHERE p.[Id] = s.Id);
GO

-- 2.3. Nhân sự (EmployeeInformation — Id VARCHAR(12)) cho cả 3 công ty (15 nhân sự)
-- Sửa: Bỏ UPDATE ghi đè hồ sơ NV001 đã có, để không thay đổi dữ liệu người dùng đã nhập.
-- Sửa: NV001 trước đây chỉ được UPDATE, không được INSERT. Nếu CSDL hiện hữu không có NV001
--      (ví dụ hồ sơ mẫu bị xóa, hoặc CSDL tạo từ bản HRM.sql cũ chưa seed NV001), các bảng con
--      tham chiếu NV001 bị lỗi Msg 547 khóa ngoại tới EmployeeInformation.Id.
-- Sửa: Nạp từng nhân sự một. Nếu UNIQUE UserId hoặc CitizenId đã thuộc một mã khác thì vẫn tạo
--      đúng mã nhân sự mà dữ liệu con cần, chỉ để trống cột bị trùng, và in cảnh báo tiếng Việt.

IF OBJECT_ID(N'tempdb..#SrcEmp') IS NOT NULL DROP TABLE #SrcEmp;
CREATE TABLE #SrcEmp (
    [Seq] INT NOT NULL PRIMARY KEY,
    [Id] VARCHAR(12) NOT NULL,
    [UserId] UNIQUEIDENTIFIER NULL,
    [FullName] NVARCHAR(150) NOT NULL,
    [FN] NVARCHAR(80) NULL,
    [LN] NVARCHAR(80) NULL,
    [BDay] DATE NULL,
    [Gender] BIT NULL,
    [Marital] NVARCHAR(50) NULL,
    [CCCD] VARCHAR(20) NULL,
    [MST] VARCHAR(20) NULL,
    [BHXH] VARCHAR(20) NULL,
    [Dep] INT NOT NULL,
    [Bank] NVARCHAR(100) NULL,
    [Acc] VARCHAR(30) NULL,
    [Branch] NVARCHAR(150) NULL,
    [Dept] VARCHAR(10) NULL,
    [Pos] VARCHAR(10) NULL,
    [Mgr] VARCHAR(12) NULL,
    [Hire] DATE NULL,
    [ProbEnd] DATE NULL,
    [Status] VARCHAR(20) NOT NULL,
    [Cmp] VARCHAR(10) NOT NULL
);

INSERT INTO #SrcEmp
    ([Seq], [Id], [UserId], [FullName], [FN], [LN], [BDay], [Gender], [Marital], [CCCD], [MST], [BHXH], [Dep], [Bank], [Acc], [Branch], [Dept], [Pos], [Mgr], [Hire], [ProbEnd], [Status], [Cmp])
SELECT 1, 'NV001', 'a0000000-0000-4000-8000-000000000002', N'Nguyễn Minh Khang', N'Khang', N'Nguyễn Minh', '1996-05-14', 1, N'Độc thân', '079096012345', '8451209876', '7916012345', 0, N'Vietcombank', '0071001122334', N'Chi nhánh TP.HCM', 'PB_AB_DEV', 'CV_AB_DV', NULL, '2024-03-01', NULL, 'Active', 'CMP_AB'
UNION ALL SELECT 2, 'NVA001', NULL, N'Nguyễn Hoàng Minh', N'Minh', N'Nguyễn Hoàng', '1982-04-12', 1, N'Đã kết hôn', '079082001122', '8012345001', '7908200112', 2, N'Vietcombank', '0071000888999', N'CN Sài Gòn', 'PB_A_BGD', 'CV_A_GD', NULL, '2020-01-10', NULL, 'Active', 'CMP_A'
UNION ALL SELECT 3, 'NVA002', 'a0000000-0000-4000-8000-000000000011', N'Trần Thị Lan Anh', N'Lan Anh', N'Trần Thị', '1989-08-22', 0, N'Đã kết hôn', '079189003344', '8012345002', '7908900334', 1, N'Techcombank', '19035566778801', N'CN Quận 1', 'PB_A_HCNS', 'CV_A_TP', 'NVA001', '2021-06-01', NULL, 'Active', 'CMP_A'
UNION ALL SELECT 4, 'NVA003', 'a0000000-0000-4000-8000-000000000012', N'Lê Văn Phúc', N'Phúc', N'Lê Văn', '1991-11-05', 1, N'Đã kết hôn', '079091005566', '8012345003', '7909100556', 1, N'BIDV', '31010002233445', N'CN Bến Thành', 'PB_A_TCKT', 'CV_A_CV', 'NVA001', '2022-02-15', NULL, 'Active', 'CMP_A'
UNION ALL SELECT 5, 'NVA004', NULL, N'Phạm Thu Hương', N'Hương', N'Phạm Thu', '1998-03-19', 0, N'Độc thân', '079198007788', '8012345004', '7909800778', 0, N'ACB', '168899221', N'CN Tân Định', 'PB_A_IT', 'CV_A_CV', 'NVA001', '2026-12-05', '2027-02-04', 'Probation', 'CMP_A'
UNION ALL SELECT 6, 'NVA005', 'a0000000-0000-4000-8000-000000000013', N'Đỗ Quốc Bảo', N'Bảo', N'Đỗ Quốc', '1987-09-30', 1, N'Đã kết hôn', '001087009900', '8012345005', '0108700990', 2, N'MB Bank', '0901234567890', N'CN Ba Đình', 'PB_A_TCKT', 'CV_A_TP', 'NVA001', '2021-09-01', NULL, 'Active', 'CMP_A'
UNION ALL SELECT 7, 'NVA006', NULL, N'Vũ Ngọc Diệp', N'Diệp', N'Vũ Ngọc', '1995-07-11', 0, N'Độc thân', '079195011223', '8012345006', '7909501122', 0, N'Vietcombank', '0071009988776', N'CN Kỳ Đồng', 'PB_A_HCNS', 'CV_A_NV', 'NVA002', '2023-04-10', NULL, 'OnLeave', 'CMP_A'
UNION ALL SELECT 8, 'NVAB001', 'a0000000-0000-4000-8000-000000000014', N'Hoàng Đức Thắng', N'Thắng', N'Hoàng Đức', '1988-02-18', 1, N'Đã kết hôn', '079088022334', '8022345001', '7908802233', 2, N'Techcombank', '19037788990011', N'CN Thủ Đức', 'PB_AB_DEV', 'CV_AB_TP', NULL, '2021-03-01', NULL, 'Active', 'CMP_AB'
UNION ALL SELECT 9, 'NVAB002', 'a0000000-0000-4000-8000-000000000015', N'Bùi Thị Mai', N'Mai', N'Bùi Thị', '1993-06-25', 0, N'Đã kết hôn', '079193033445', '8022345002', '7909303344', 1, N'ACB', '223344556', N'CN Thủ Đức', 'PB_AB_QA', 'CV_AB_TL', 'NVAB001', '2022-07-01', NULL, 'Active', 'CMP_AB'
UNION ALL SELECT 10, 'NVAB003', NULL, N'Ngô Quang Huy', N'Huy', N'Ngô Quang', '1999-12-03', 1, N'Độc thân', '079099044556', '8022345003', '7909904455', 0, N'MB Bank', '0987654321001', N'CN Quận 9', 'PB_AB_DEV', 'CV_AB_DV', 'NVAB001', '2026-12-10', '2027-02-09', 'Probation', 'CMP_AB'
UNION ALL SELECT 11, 'NVAB004', NULL, N'Đinh Thị Thanh Tâm', N'Tâm', N'Đinh Thị', '1994-10-08', 0, N'Độc thân', '079194055667', '8022345004', '7909405566', 0, N'Vietcombank', '0071005544332', N'CN Thủ Đức', 'PB_AB_SAL', 'CV_AB_SL', 'NVAB001', '2023-08-15', NULL, 'Active', 'CMP_AB'
UNION ALL SELECT 12, 'NVAC001', 'a0000000-0000-4000-8000-000000000016', N'Trịnh Minh Tuấn', N'Tuấn', N'Trịnh Minh', '1986-01-27', 1, N'Đã kết hôn', '048086066778', '8032345001', '4808606677', 2, N'BIDV', '56110001122334', N'CN Đà Nẵng', 'PB_AC_OPS', 'CV_AC_TP', NULL, '2021-05-01', NULL, 'Active', 'CMP_AC'
UNION ALL SELECT 13, 'NVAC002', 'a0000000-0000-4000-8000-000000000017', N'Phan Thị Kim Ngân', N'Ngân', N'Phan Thị', '1995-09-16', 0, N'Độc thân', '048195077889', '8032345002', '4809507788', 0, N'Vietcombank', '0041000334455', N'CN Hải Châu', 'PB_AC_MKT', 'CV_AC_NV', 'NVAC001', '2023-02-01', NULL, 'Active', 'CMP_AC'
UNION ALL SELECT 14, 'NVAC003', NULL, N'Lý Thành Đạt', N'Đạt', N'Lý Thành', '2000-04-02', 1, N'Độc thân', '048000088990', '8032345003', '4800008899', 0, N'Techcombank', '19039900112233', N'CN Đà Nẵng', 'PB_AC_MKT', 'CV_AC_NV', 'NVAC001', '2026-12-15', '2027-02-14', 'Probation', 'CMP_AC'
UNION ALL SELECT 15, 'NVAC004', NULL, N'Mai Hồng Nhung', N'Nhung', N'Mai Hồng', '1992-03-09', 0, N'Đã kết hôn', '048192099001', '8032345004', '4809209900', 1, N'ACB', '778899001', N'CN Sơn Trà', 'PB_AC_OPS', 'CV_AC_NV', 'NVAC001', '2022-01-10', NULL, 'Resigned', 'CMP_AC';

-- Thêm mới: Kiểm tra trước, báo mã nhân sự mẫu còn thiếu và các UserId/CCCD đã bị nhân sự khác giữ.
DECLARE @Missing NVARCHAR(400) = N'';
SELECT @Missing = @Missing + CASE WHEN @Missing = N'' THEN N'' ELSE N', ' END + s.[Id]
FROM #SrcEmp s
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] e WHERE e.[Id] = s.[Id]);
IF @Missing <> N''
    PRINT N'Kiểm tra trước: sẽ bổ sung các mã nhân sự mẫu chưa có: ' + @Missing + N'.';
ELSE
    PRINT N'Kiểm tra trước: đủ các mã nhân sự mẫu, giữ nguyên hồ sơ hiện có.';

DECLARE @Conflict NVARCHAR(400);
DECLARE curConflict CURSOR LOCAL FAST_FORWARD FOR
    SELECT N'Cảnh báo: mã ' + s.[Id]
         + CASE
             WHEN s.[UserId] IS NOT NULL AND EXISTS (
                    SELECT 1 FROM [dbo].[EmployeeInformation] e
                    WHERE e.[UserId] = s.[UserId] AND e.[Id] <> s.[Id] AND e.[IsDeleted] = 0)
             THEN N' có UserId đã gắn với nhân sự khác'
             ELSE N''
           END
         + CASE
             WHEN s.[CCCD] IS NOT NULL AND EXISTS (
                    SELECT 1 FROM [dbo].[EmployeeInformation] e
                    WHERE e.[CitizenId] = s.[CCCD] AND e.[Id] <> s.[Id] AND e.[IsDeleted] = 0)
             THEN N' có CCCD đã thuộc nhân sự khác'
             ELSE N''
           END
         + N'.'
    FROM #SrcEmp s
    WHERE NOT EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] e WHERE e.[Id] = s.[Id])
      AND (
            (s.[UserId] IS NOT NULL AND EXISTS (
                SELECT 1 FROM [dbo].[EmployeeInformation] e
                WHERE e.[UserId] = s.[UserId] AND e.[Id] <> s.[Id] AND e.[IsDeleted] = 0))
         OR (s.[CCCD] IS NOT NULL AND EXISTS (
                SELECT 1 FROM [dbo].[EmployeeInformation] e
                WHERE e.[CitizenId] = s.[CCCD] AND e.[Id] <> s.[Id] AND e.[IsDeleted] = 0))
      );
OPEN curConflict;
FETCH NEXT FROM curConflict INTO @Conflict;
WHILE @@FETCH_STATUS = 0
BEGIN
    PRINT @Conflict;
    FETCH NEXT FROM curConflict INTO @Conflict;
END
CLOSE curConflict;
DEALLOCATE curConflict;

DECLARE @Seq INT = 1;
DECLARE @Id VARCHAR(12), @UserId UNIQUEIDENTIFIER, @FullName NVARCHAR(150), @FN NVARCHAR(80), @LN NVARCHAR(80);
DECLARE @BDay DATE, @Gender BIT, @Marital NVARCHAR(50), @CCCD VARCHAR(20), @MST VARCHAR(20), @BHXH VARCHAR(20);
DECLARE @Dep INT, @Bank NVARCHAR(100), @Acc VARCHAR(30), @Branch NVARCHAR(150);
DECLARE @Dept VARCHAR(10), @Pos VARCHAR(10), @Mgr VARCHAR(12), @Hire DATE, @ProbEnd DATE, @Status VARCHAR(20), @Cmp VARCHAR(10);

WHILE @Seq <= 15
BEGIN
    SELECT @Id = [Id], @UserId = [UserId], @FullName = [FullName], @FN = [FN], @LN = [LN],
           @BDay = [BDay], @Gender = [Gender], @Marital = [Marital], @CCCD = [CCCD], @MST = [MST], @BHXH = [BHXH],
           @Dep = [Dep], @Bank = [Bank], @Acc = [Acc], @Branch = [Branch], @Dept = [Dept], @Pos = [Pos], @Mgr = [Mgr],
           @Hire = [Hire], @ProbEnd = [ProbEnd], @Status = [Status], @Cmp = [Cmp]
    FROM #SrcEmp
    WHERE [Seq] = @Seq;

    IF NOT EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] e WHERE e.[Id] = @Id)
    BEGIN
        -- Sửa: Không gán UserId nếu tài khoản đó đã liên kết với một nhân sự khác, tránh lỗi UNIQUE và vẫn giữ đúng mã nhân sự.
        IF @UserId IS NOT NULL AND EXISTS (
            SELECT 1 FROM [dbo].[EmployeeInformation] e
            WHERE e.[UserId] = @UserId AND e.[IsDeleted] = 0)
            SET @UserId = NULL;

        -- Sửa: Không gán CCCD nếu CCCD đó đã thuộc nhân sự khác, tránh lỗi UNIQUE làm mất cả mã nhân sự.
        IF @CCCD IS NOT NULL AND EXISTS (
            SELECT 1 FROM [dbo].[EmployeeInformation] e
            WHERE e.[CitizenId] = @CCCD AND e.[IsDeleted] = 0)
            SET @CCCD = NULL;

        -- Sửa: Bỏ phòng ban/chức vụ/quản lý nếu mã tham chiếu chưa tồn tại, để INSERT nhân sự không bị lỗi khóa ngoại.
        IF @Dept IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [dbo].[Department] d WHERE d.[Id] = @Dept)
            SET @Dept = NULL;
        IF @Pos IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [dbo].[CompanyPosition] p WHERE p.[Id] = @Pos)
            SET @Pos = NULL;
        IF @Mgr IS NOT NULL AND NOT EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] m WHERE m.[Id] = @Mgr)
            SET @Mgr = NULL;

        BEGIN TRY
            INSERT INTO [dbo].[EmployeeInformation]
                ([Id], [UserId], [DisplayName], [FirstName], [LastName], [Birthday], [Gender], [MaritalStatus], [Nationality],
                 [CitizenId], [TaxCode], [SocialInsuranceNo], [DependentCount], [BankName], [BankAccountNo], [BankBranch],
                 [IdDepartment], [IdPosition], [DirectManagerId], [HireDate], [ProbationEndDate], [EmploymentStatus], [CompanyId], [IsDeleted])
            VALUES
                (@Id, @UserId, @FullName, @FN, @LN, @BDay, @Gender, @Marital, N'Việt Nam',
                 @CCCD, @MST, @BHXH, @Dep, @Bank, @Acc, @Branch,
                 @Dept, @Pos, @Mgr, @Hire, @ProbEnd, @Status, @Cmp, 0);
        END TRY
        BEGIN CATCH
            PRINT N'Không thể thêm nhân sự ' + @Id + N': ' + ERROR_MESSAGE();
        END CATCH
    END

    SET @Seq += 1;
END

-- Thêm mới: Gắn quản lý trực tiếp nếu hồ sơ mẫu chưa có quản lý và mã quản lý đã tồn tại; không ghi đè quản lý người dùng đã chọn.
UPDATE e
SET e.[DirectManagerId] = s.[Mgr]
FROM [dbo].[EmployeeInformation] e
INNER JOIN #SrcEmp s ON s.[Id] = e.[Id]
WHERE e.[DirectManagerId] IS NULL
  AND s.[Mgr] IS NOT NULL
  AND EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] m WHERE m.[Id] = s.[Mgr]);

-- Sửa: Chỉ gắn trưởng phòng khi nhân sự trưởng phòng đã tồn tại, tránh lỗi FK_Department_ManagerEmployee.
UPDATE [dbo].[Department] SET [ManagerEmployeeId] = 'NVA001'  WHERE [Id] = 'PB_A_BGD'  AND [ManagerEmployeeId] IS NULL AND EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] e WHERE e.[Id] = 'NVA001');
UPDATE [dbo].[Department] SET [ManagerEmployeeId] = 'NVA002'  WHERE [Id] = 'PB_A_HCNS' AND [ManagerEmployeeId] IS NULL AND EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] e WHERE e.[Id] = 'NVA002');
UPDATE [dbo].[Department] SET [ManagerEmployeeId] = 'NVA005'  WHERE [Id] = 'PB_A_TCKT' AND [ManagerEmployeeId] IS NULL AND EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] e WHERE e.[Id] = 'NVA005');
UPDATE [dbo].[Department] SET [ManagerEmployeeId] = 'NVAB001' WHERE [Id] = 'PB_AB_DEV' AND [ManagerEmployeeId] IS NULL AND EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] e WHERE e.[Id] = 'NVAB001');
UPDATE [dbo].[Department] SET [ManagerEmployeeId] = 'NVAB002' WHERE [Id] = 'PB_AB_QA'  AND [ManagerEmployeeId] IS NULL AND EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] e WHERE e.[Id] = 'NVAB002');
UPDATE [dbo].[Department] SET [ManagerEmployeeId] = 'NVAC001' WHERE [Id] = 'PB_AC_OPS' AND [ManagerEmployeeId] IS NULL AND EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] e WHERE e.[Id] = 'NVAC001');

DROP TABLE #SrcEmp;
GO

-- 2.4. Liên hệ nhân sự (EmployeeContact)
;WITH SrcContact AS (
    SELECT 'NVA001' AS Emp, '0903111001' AS PPhone, '02838221001' AS WPhone, 'minh.nh@gmail.com' AS PEmail, 'minh.nh@contellation.vn' AS WEmail, N'Nguyễn Thị Hoa' AS EmName, N'Vợ' AS EmRel, '0903111999' AS EmPhone
    UNION ALL SELECT 'NVA002',  '0903111002', '02838221002', 'lananh.tt@gmail.com',  'hr.a@contellation.vn',       N'Trần Văn Hùng',    N'Chồng', '0903111998'
    UNION ALL SELECT 'NVA003',  '0903111003', '02838221003', 'phuc.lv@gmail.com',    'payroll.a@contellation.vn',  N'Lê Thị Hồng',      N'Vợ',    '0903111997'
    UNION ALL SELECT 'NVA004',  '0903111004', '02838221004', 'huong.pt@gmail.com',   'huong.pt@contellation.vn',   N'Phạm Văn Nam',     N'Cha',   '0903111996'
    UNION ALL SELECT 'NVA005',  '0903111005', '02838221005', 'bao.dq@gmail.com',     'auditor.a@contellation.vn',  N'Đỗ Thị Thanh',     N'Vợ',    '0903111995'
    UNION ALL SELECT 'NV001',   '0908222000', '02838222000', 'khang.nm@gmail.com',   'nv001@contellation.vn',      N'Nguyễn Văn Bình',  N'Cha',   '0908222990'
    UNION ALL SELECT 'NVAB001', '0908222001', '02838222001', 'thang.hd@gmail.com',   'manager.ab@contellation.vn', N'Hoàng Thị Liên',   N'Vợ',    '0908222991'
    UNION ALL SELECT 'NVAB002', '0908222002', '02838222002', 'mai.bt@gmail.com',     'lead.ab@contellation.vn',    N'Bùi Văn Dũng',     N'Chồng', '0908222992'
    UNION ALL SELECT 'NVAB003', '0908222003', '02838222003', 'huy.nq@gmail.com',     'huy.nq@contellation.vn',     N'Ngô Văn Thành',    N'Cha',   '0908222993'
    UNION ALL SELECT 'NVAC001', '0905333001', '02363883001', 'tuan.tm@gmail.com',    'manager.ac@contellation.vn', N'Trịnh Thị Thảo',   N'Vợ',    '0905333991'
    UNION ALL SELECT 'NVAC002', '0905333002', '02363883002', 'ngan.ptk@gmail.com',   'nv.ac@contellation.vn',      N'Phan Văn Sơn',     N'Cha',   '0905333992'
    UNION ALL SELECT 'NVAC003', '0905333003', '02363883003', 'dat.lt@gmail.com',     'dat.lt@contellation.vn',     N'Lý Thị Kim',       N'Mẹ',    '0905333993'
)
INSERT INTO [dbo].[EmployeeContact] ([IdEmployee], [PersonalPhone], [WorkPhone], [PersonalEmail], [WorkEmail], [EmergencyContactName], [EmergencyRelationship], [EmergencyPhone], [IsPrimary], [IsDeleted])
SELECT s.Emp, s.PPhone, s.WPhone, s.PEmail, s.WEmail, s.EmName, s.EmRel, s.EmPhone, 1, 0
FROM SrcContact s
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[EmployeeContact] c WHERE c.[IdEmployee] = s.Emp AND c.[IsPrimary] = 1)
  -- Sửa: Chỉ thêm liên hệ khi nhân sự đã tồn tại, tránh Msg 547 nếu mã nhân sự mẫu bị thiếu.
  AND EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] e WHERE e.[Id] = s.Emp);
GO

-- Sửa: Địa chỉ mẫu dùng mô hình 2 cấp từ 01/07/2025 (Permanent / Temporary / Hometown).
-- Tra cứu theo mã chính thức thay vì Id tự tăng; không dùng dữ liệu dự phòng để tránh gán sai Phường/Xã.
;WITH SrcAddr AS (
    SELECT 'NVA001' AS Emp, 'Permanent' AS AType, '79' AS ProvinceCode, '26740' AS WardCode, N'120 Nguyễn Huệ' AS Street, CAST(1 AS BIT) AS IsPrim
    UNION ALL SELECT 'NVA001', 'Hometown', '01', '00070', N'Số 15 Phố Trúc Bạch', CAST(0 AS BIT)
    UNION ALL SELECT 'NVA002', 'Permanent', '79', '26743', N'45 Lê Lợi', CAST(1 AS BIT)
    UNION ALL SELECT 'NVA002', 'Temporary', '01', '00082', N'88 Hai Bà Trưng', CAST(0 AS BIT)
    UNION ALL SELECT 'NVA003', 'Permanent', '79', '27139', N'22 Võ Văn Tần', CAST(1 AS BIT)
    UNION ALL SELECT 'NVA004', 'Temporary', '01', '00004', N'19A Điện Biên Phủ', CAST(1 AS BIT)
    UNION ALL SELECT 'NV001', 'Permanent', '79', '26800', N'34 Võ Văn Ngân', CAST(1 AS BIT)
    UNION ALL SELECT 'NVAB001', 'Permanent', '79', '27094', N'102 Xa lộ Hà Nội', CAST(1 AS BIT)
    UNION ALL SELECT 'NVAB002', 'Temporary', '79', '26890', N'56 Phạm Văn Đồng', CAST(1 AS BIT)
    UNION ALL SELECT 'NVAC001', 'Permanent', '92', '31135', N'78 Nguyễn Văn Linh', CAST(1 AS BIT)
    UNION ALL SELECT 'NVAC002', 'Hometown', '48', '20242', N'14 Bạch Đằng', CAST(1 AS BIT)
)
INSERT INTO [dbo].[EmployeeAddress] ([IdEmployee], [AddressType], [WardId], [Ward2025Id], [StreetAddress], [IsPrimary])
SELECT s.Emp, s.AType, NULL, w.[Id], s.Street,
       -- Sửa: Nếu nhân sự đã có địa chỉ cùng loại từ trước, thêm địa chỉ mẫu mới ở dạng không phải địa chỉ chính.
       CASE WHEN EXISTS (SELECT 1 FROM [dbo].[EmployeeAddress] a WHERE a.[IdEmployee] = s.Emp AND a.[AddressType] = s.AType)
            THEN CAST(0 AS BIT) ELSE s.IsPrim END
FROM SrcAddr s
INNER JOIN [dbo].[VnWard2025] w ON w.[Code] = s.WardCode
INNER JOIN [dbo].[VnProvince2025] p ON p.[Id] = w.[ProvinceId] AND p.[Code] = s.ProvinceCode
-- Sửa: Chỉ thêm một địa chỉ mới cho mỗi nhân sự và loại địa chỉ; chạy lại không tạo trùng và giữ nguyên địa chỉ cũ.
WHERE NOT EXISTS (
        SELECT 1 FROM [dbo].[EmployeeAddress] a
        WHERE a.[IdEmployee] = s.Emp AND a.[AddressType] = s.AType
          AND (a.[Ward2025Id] IS NOT NULL)
      )
  -- Sửa: Chỉ thêm địa chỉ khi nhân sự đã tồn tại, tránh Msg 547 khóa ngoại.
  AND EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] e WHERE e.[Id] = s.Emp);
GO

-- 2.6. Gia đình & Người phụ thuộc (EmployeeFamily)
;WITH SrcFam AS (
    SELECT 'CMP_A' AS Cmp, 'NVA001' AS Emp, N'Nguyễn Thị Hoa'    AS Name, 'Spouse' AS Rel, CAST('1985-06-10' AS DATE) AS DOB, '0903111999' AS Phone, CAST(0 AS BIT) AS IsDep, CAST(1 AS BIT) AS IsEm
    UNION ALL SELECT 'CMP_A',  'NVA001',  N'Nguyễn Hoàng Gia Huy', 'Child',  '2012-09-01', NULL,         1, 0
    UNION ALL SELECT 'CMP_A',  'NVA001',  N'Nguyễn Hoàng Bảo An',  'Child',  '2016-03-14', NULL,         1, 0
    UNION ALL SELECT 'CMP_A',  'NVA002',  N'Trần Gia Bảo',         'Child',  '2018-11-20', NULL,         1, 0
    UNION ALL SELECT 'CMP_A',  'NVA003',  N'Lê Minh Khôi',         'Child',  '2020-05-05', NULL,         1, 0
    UNION ALL SELECT 'CMP_AB', 'NVAB001', N'Hoàng Gia Minh',       'Child',  '2015-08-12', NULL,         1, 0
    UNION ALL SELECT 'CMP_AB', 'NVAB002', N'Bùi Ngọc Hân',         'Child',  '2021-01-19', NULL,         1, 0
    UNION ALL SELECT 'CMP_AC', 'NVAC001', N'Trịnh Thảo Vy',        'Child',  '2014-07-22', NULL,         1, 0
)
INSERT INTO [dbo].[EmployeeFamily] ([CompanyId], [IdEmployee], [FullName], [Relationship], [DateOfBirth], [Phone], [IsDependent], [IsEmergencyContact], [IsDeleted])
SELECT s.Cmp, s.Emp, s.Name, s.Rel, s.DOB, s.Phone, s.IsDep, s.IsEm, 0
FROM SrcFam s
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[EmployeeFamily] f WHERE f.[IdEmployee] = s.Emp AND f.[FullName] = s.Name)
  -- Sửa: Chỉ thêm người thân khi nhân sự đã tồn tại, tránh Msg 547 khóa ngoại.
  AND EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] e WHERE e.[Id] = s.Emp);
GO

-- 2.7. Tài khoản ngân hàng (EmployeeBankAccount)
INSERT INTO [dbo].[EmployeeBankAccount] ([CompanyId], [IdEmployee], [BankName], [BankCode], [BranchName], [AccountNumber], [AccountHolderName], [IsPrimary], [IsDeleted])
SELECT e.[CompanyId], e.[Id], e.[BankName],
       CASE e.[BankName] WHEN N'Vietcombank' THEN 'VCB' WHEN N'Techcombank' THEN 'TCB' WHEN N'BIDV' THEN 'BIDV' WHEN N'ACB' THEN 'ACB' ELSE 'MB' END,
       e.[BankBranch], e.[BankAccountNo], UPPER(e.[DisplayName]), 1, 0
FROM [dbo].[EmployeeInformation] e
WHERE e.[BankAccountNo] IS NOT NULL
  AND NOT EXISTS (SELECT 1 FROM [dbo].[EmployeeBankAccount] b WHERE b.[IdEmployee] = e.[Id] AND b.[AccountNumber] = e.[BankAccountNo]);
GO

-- 2.8. Hợp đồng lao động (EmploymentContract + EmployeeContract) — có hợp đồng sắp hết hạn trong 30 ngày kể từ 30/12/2026
;WITH SrcContract AS (
    SELECT 'CMP_A' AS Cmp, 'NVA001' AS Emp, 'HDLD-A-2020-001' AS No, 'Indefinite' AS CType, CAST('2020-01-10' AS DATE) AS SDate, NULL AS EDate, CAST(48000000 AS DECIMAL(18,2)) AS BaseSal, CAST(36000000 AS DECIMAL(18,2)) AS InsSal, 'Active' AS Status
    UNION ALL SELECT 'CMP_A',  'NVA002',  'HDLD-A-2024-002',  'FixedTerm',  '2024-01-15', '2027-01-14', 28000000, 24000000, 'Active' -- Sắp hết hạn trong 15 ngày!
    UNION ALL SELECT 'CMP_A',  'NVA003',  'HDLD-A-2023-003',  'Indefinite', '2023-02-15', NULL,         22000000, 20000000, 'Active'
    UNION ALL SELECT 'CMP_A',  'NVA004',  'HDTV-A-2026-004',  'Probation',  '2026-12-05', '2027-02-04', 16000000, 14000000, 'Active'
    UNION ALL SELECT 'CMP_A',  'NVA005',  'HDLD-A-2022-005',  'Indefinite', '2022-09-01', NULL,         30000000, 26000000, 'Active'
    UNION ALL SELECT 'CMP_AB', 'NV001',   'HDLD-AB-2025-001', 'FixedTerm',  '2025-01-20', '2027-01-19', 20000000, 18000000, 'Active' -- Sắp hết hạn trong 20 ngày!
    UNION ALL SELECT 'CMP_AB', 'NVAB001', 'HDLD-AB-2021-002', 'Indefinite', '2021-03-01', NULL,         35000000, 30000000, 'Active'
    UNION ALL SELECT 'CMP_AB', 'NVAB002', 'HDLD-AB-2023-003', 'Indefinite', '2023-07-01', NULL,         26000000, 22000000, 'Active'
    UNION ALL SELECT 'CMP_AB', 'NVAB003', 'HDTV-AB-2026-004', 'Probation',  '2026-12-10', '2027-02-09', 17000000, 15000000, 'Active'
    UNION ALL SELECT 'CMP_AB', 'NVAB004', 'HDLD-AB-2024-005', 'FixedTerm',  '2024-08-15', '2027-08-14', 19000000, 17000000, 'Active'
    UNION ALL SELECT 'CMP_AC', 'NVAC001', 'HDLD-AC-2022-001', 'Indefinite', '2022-05-01', NULL,         32000000, 28000000, 'Active'
    UNION ALL SELECT 'CMP_AC', 'NVAC002', 'HDLD-AC-2025-002', 'FixedTerm',  '2025-01-25', '2027-01-24', 16000000, 14000000, 'Active' -- Sắp hết hạn trong 25 ngày!
    UNION ALL SELECT 'CMP_AC', 'NVAC003', 'HDTV-AC-2026-003', 'Probation',  '2026-12-15', '2027-02-14', 14000000, 12000000, 'Active'
)
INSERT INTO [dbo].[EmploymentContract] ([CompanyId], [IdEmployee], [ContractNumber], [ContractType], [StartDate], [EndDate], [BaseSalary], [InsuranceSalary], [ContractStatus], [SignedDate], [RenewalAlertDays], [IsDeleted])
SELECT s.Cmp, s.Emp, s.No, s.CType, s.SDate, s.EDate, s.BaseSal, s.InsSal, s.Status, s.SDate, 30, 0
FROM SrcContract s
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[EmploymentContract] c WHERE c.[ContractNumber] = s.No)
  -- Sửa: Chỉ thêm hợp đồng khi nhân sự đã tồn tại, tránh Msg 547 khóa ngoại.
  AND EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] e WHERE e.[Id] = s.Emp);

INSERT INTO [dbo].[EmployeeContract] ([ContractNo], [IdEmployee], [ContractType], [BaseSalary], [InsuranceSalary], [KpiBonusBase], [RegionCode], [EffectiveFrom], [EffectiveTo], [IsActive])
SELECT ec.[ContractNumber], ec.[IdEmployee], ec.[ContractType], ec.[BaseSalary], ec.[InsuranceSalary], ROUND(ec.[BaseSalary] * 0.15, 0), 1, ec.[StartDate], ec.[EndDate], 1
FROM [dbo].[EmploymentContract] ec
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[EmployeeContract] x WHERE x.[ContractNo] = ec.[ContractNumber])
  -- Sửa: Chỉ sao chép hợp đồng khi nhân sự của hợp đồng còn tồn tại.
  AND EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] e WHERE e.[Id] = ec.[IdEmployee]);
GO

-- 2.9. Giấy tờ hồ sơ nhân sự (EmployeeRequiredDocument) — có giấy tờ quá hạn (Overdue) để hiển thị cảnh báo Dashboard
;WITH SrcDoc AS (
    SELECT 'CMP_A' AS Cmp, 'NVA004' AS Emp, 'HEALTH_CERT' AS DType, N'Giấy khám sức khỏe (Thông tư 32)' AS DName, CAST('2026-12-20' AS DATE) AS Due, NULL AS Sub, 'Overdue' AS Status
    UNION ALL SELECT 'CMP_A',  'NVA004',  'CRIMINAL_REC', N'Lý lịch tư pháp số 1',                  '2026-12-25', NULL,         'Pending'
    UNION ALL SELECT 'CMP_A',  'NVA002',  'DEGREE',       N'Bản sao công chứng Bằng Đại học',       '2021-06-15', '2021-06-10', 'Verified'
    UNION ALL SELECT 'CMP_AB', 'NVAB003', 'HEALTH_CERT',  N'Giấy khám sức khỏe định kỳ',            '2026-12-22', NULL,         'Overdue'
    UNION ALL SELECT 'CMP_AB', 'NV001',   'CCCD',         N'Bản sao CCCD gắn chip',                 '2024-03-10', '2024-03-05', 'Verified'
    UNION ALL SELECT 'CMP_AC', 'NVAC003', 'DEGREE',       N'Bản sao công chứng Bằng tốt nghiệp',    '2026-12-24', NULL,         'Overdue'
    UNION ALL SELECT 'CMP_AC', 'NVAC002', 'TAX_REG',      N'Tờ khai đăng ký MST cá nhân',           '2023-02-15', '2023-02-12', 'Submitted'
)
INSERT INTO [dbo].[EmployeeRequiredDocument] ([CompanyId], [IdEmployee], [DocumentType], [DocumentName], [IsMandatory], [DueDate], [SubmittedDate], [Status], [IsDeleted])
SELECT s.Cmp, s.Emp, s.DType, s.DName, 1, s.Due, s.Sub, s.Status, 0
FROM SrcDoc s
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[EmployeeRequiredDocument] d WHERE d.[IdEmployee] = s.Emp AND d.[DocumentType] = s.DType)
  -- Sửa: Chỉ thêm giấy tờ khi nhân sự đã tồn tại, tránh Msg 547 khóa ngoại.
  AND EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] e WHERE e.[Id] = s.Emp);
GO

-- 2.10. Đánh giá thử việc (EmployeeProbationEvaluation)
;WITH SrcProb AS (
    SELECT 'CMP_A' AS Cmp, 'NVA004' AS Emp, 'NVA002' AS EvalId, CAST('2026-12-05' AS DATE) AS SDate, CAST('2027-02-04' AS DATE) AS EDate, CAST('2026-12-28' AS DATE) AS EvalDate, 8.5 AS Sk, 9.0 AS At, 8.5 AS Cu, 8.7 AS Ov, 'Pending' AS Res, N'Nắm bắt hệ thống nhanh, đang chờ đánh giá cuối kỳ thử việc.' AS Cmt
    UNION ALL SELECT 'CMP_AB', 'NVAB003', 'NVAB001', '2026-12-10', '2027-02-09', '2026-12-29', 8.0, 8.5, 9.0, 8.5, 'Pending', N'Code sạch, phối hợp tốt với nhóm QA.'
    UNION ALL SELECT 'CMP_AB', 'NV001',   'NVAB001', '2024-03-01', '2024-04-30', '2024-04-25', 9.0, 9.0, 8.8, 8.9, 'Passed',  N'Hoàn thành xuất sắc mục tiêu thử việc, ký hợp đồng chính thức.'
    UNION ALL SELECT 'CMP_AC', 'NVAC003', 'NVAC001', '2026-12-15', '2027-02-14', '2026-12-29', 7.5, 8.0, 8.0, 7.8, 'Extended',N'Đề xuất gia hạn theo dõi thêm 15 ngày về kỹ năng báo cáo.'
)
INSERT INTO [dbo].[EmployeeProbationEvaluation] ([CompanyId], [IdEmployee], [EvaluatorId], [ProbationStartDate], [ProbationEndDate], [EvaluationDate], [SkillScore], [AttitudeScore], [CultureFitScore], [OverallScore], [Result], [Comments], [IsDeleted])
SELECT s.Cmp, s.Emp, s.EvalId, s.SDate, s.EDate, s.EvalDate, s.Sk, s.At, s.Cu, s.Ov, s.Res, s.Cmt, 0
FROM SrcProb s
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[EmployeeProbationEvaluation] p WHERE p.[IdEmployee] = s.Emp AND p.[EvaluationDate] = s.EvalDate)
  -- Sửa: Chỉ thêm đánh giá thử việc khi nhân sự và người đánh giá đều đã tồn tại.
  AND EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] e WHERE e.[Id] = s.Emp)
  AND (s.EvalId IS NULL OR EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] ev WHERE ev.[Id] = s.EvalId));
GO

-- 2.11. Chế độ làm việc (WorkRegime & EmployeeWorkRegime) và Quỹ phép năm (EmployeeLeaveBalance)
;WITH SrcReg AS (
    SELECT 'WR_A_STD'  AS Id, 'CMP_A'  AS Cmp, 'STD-40H' AS Code, N'Hành chính chuẩn 40h/tuần (T2-T6)' AS Name, 8.0 AS HDay, 22.0 AS DMon
    UNION ALL SELECT 'WR_AB_STD', 'CMP_AB', 'DEV-40H', N'Kỹ thuật linh hoạt 40h/tuần (T2-T6)', 8.0, 22.0
    UNION ALL SELECT 'WR_AC_OPS', 'CMP_AC', 'OPS-48H', N'Vận hành xoay ca 48h/tuần (T2-T7)',   8.0, 26.0
)
INSERT INTO [dbo].[WorkRegime] ([Id], [CompanyId], [RegimeCode], [DisplayName], [StandardHoursPerDay], [StandardDaysPerMonth], [AllowedLateMinutes], [AllowedEarlyLeaveMinutes], [WorkDaysOfWeek], [IsDefault], [IsDeleted])
SELECT s.Id, s.Cmp, s.Code, s.Name, s.HDay, s.DMon, 10, 5, 'Mon,Tue,Wed,Thu,Fri', 1, 0
FROM SrcReg s
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[WorkRegime] w WHERE w.[Id] = s.Id);

INSERT INTO [dbo].[EmployeeWorkRegime] ([CompanyId], [IdEmployee], [WorkRegimeId], [EffectiveFrom], [IsDeleted])
SELECT e.[CompanyId], e.[Id],
       CASE e.[CompanyId] WHEN 'CMP_A' THEN 'WR_A_STD' WHEN 'CMP_AB' THEN 'WR_AB_STD' ELSE 'WR_AC_OPS' END,
       ISNULL(e.[HireDate], '2026-01-01'), 0
FROM [dbo].[EmployeeInformation] e
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[EmployeeWorkRegime] er WHERE er.[IdEmployee] = e.[Id])
  -- Sửa: Chỉ gắn chế độ làm việc khi mã chế độ của công ty đã tồn tại.
  AND EXISTS (
        SELECT 1 FROM [dbo].[WorkRegime] wr
        WHERE wr.[Id] = CASE e.[CompanyId] WHEN 'CMP_A' THEN 'WR_A_STD' WHEN 'CMP_AB' THEN 'WR_AB_STD' ELSE 'WR_AC_OPS' END
  );

INSERT INTO [dbo].[EmployeeLeaveBalance] ([CompanyId], [IdEmployee], [LeaveTypeId], [LeaveYear], [EntitlementDays], [CarriedOverDays], [UsedDays], [RemainingDays], [IsDeleted])
SELECT e.[CompanyId], e.[Id], 'LV_AL', 2026, 12.0, 2.0, 4.5, 9.5, 0
FROM [dbo].[EmployeeInformation] e
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[EmployeeLeaveBalance] lb WHERE lb.[IdEmployee] = e.[Id] AND lb.[LeaveTypeId] = 'LV_AL' AND lb.[LeaveYear] = 2026)
  -- Sửa: Chỉ thêm quỹ phép khi loại phép LV_AL đã có trong danh mục.
  AND EXISTS (SELECT 1 FROM [dbo].[LeaveType] lt WHERE lt.[LeaveTypeId] = 'LV_AL');
GO

-- 2.12. Ca làm việc bổ sung cho CMP_AB và CMP_AC (gồm cả Ca gãy 2 khung giờ)
;WITH SrcShift AS (
    SELECT 'SHF_AB_HC' AS Id, 'ST_HC'  AS SType, 'AB-HC'  AS Code, N'Hành chính AB 08:30 - 17:30'      AS Name, CAST('08:30:00' AS TIME) AS STime, CAST('17:30:00' AS TIME) AS ETime, 8.0 AS Hrs, 1.0 AS Cred, 'CMP_AB' AS Cmp
    UNION ALL SELECT 'SHF_AB_GY', 'ST_GAY', 'AB-GAY', N'Ca gãy Hỗ trợ trực tuyến AB',      '08:00:00', '21:00:00', 8.0, 1.0, 'CMP_AB'
    UNION ALL SELECT 'SHF_AC_HC', 'ST_HC',  'AC-HC',  N'Hành chính AC 08:00 - 17:00',      '08:00:00', '17:00:00', 8.0, 1.0, 'CMP_AC'
    UNION ALL SELECT 'SHF_AC_GY', 'ST_GAY', 'AC-GAY', N'Ca gãy Vận hành AC (Sáng - Tối)',  '07:30:00', '20:30:00', 8.0, 1.0, 'CMP_AC'
)
INSERT INTO [dbo].[WorkShift] ([ShiftId], [ShiftTypeId], [ShiftCode], [DisplayName], [StartTime], [EndTime], [StandardHours], [WorkDayCredit], [GraceLateMinutes], [GraceEarlyMinutes], [IsOvernight], [NightShiftBonusRate], [IsDeleted], [CompanyId])
SELECT s.Id, s.SType, s.Code, s.Name, s.STime, s.ETime, s.Hrs, s.Cred, 10, 5, 0, 0, 0, s.Cmp
FROM SrcShift s
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[WorkShift] w WHERE w.[ShiftId] = s.Id)
  -- Sửa: Không thêm ca nếu mã ca đã được dùng bởi ca khác, tránh lỗi UNIQUE mã ca.
  AND NOT EXISTS (SELECT 1 FROM [dbo].[WorkShift] w WHERE w.[ShiftCode] = s.Code);

-- Khung giờ chi tiết cho các ca gãy bổ sung
-- Sửa: Chỉ thêm khung giờ ca gãy khi ca SHF_AB_GY đã tồn tại.
IF NOT EXISTS (SELECT 1 FROM [dbo].[WorkShiftSegment] WHERE [ShiftId] = 'SHF_AB_GY')
   AND EXISTS (SELECT 1 FROM [dbo].[WorkShift] WHERE [ShiftId] = 'SHF_AB_GY')
BEGIN
    INSERT INTO [dbo].[WorkShiftSegment] ([ShiftId], [SegmentOrder], [StartTime], [EndTime], [IsOvernight])
    VALUES ('SHF_AB_GY', 1, '08:00:00', '12:00:00', 0),
           ('SHF_AB_GY', 2, '17:00:00', '21:00:00', 0);
END
-- Sửa: Chỉ thêm khung giờ ca gãy khi ca SHF_AC_GY đã tồn tại.
IF NOT EXISTS (SELECT 1 FROM [dbo].[WorkShiftSegment] WHERE [ShiftId] = 'SHF_AC_GY')
   AND EXISTS (SELECT 1 FROM [dbo].[WorkShift] WHERE [ShiftId] = 'SHF_AC_GY')
BEGIN
    INSERT INTO [dbo].[WorkShiftSegment] ([ShiftId], [SegmentOrder], [StartTime], [EndTime], [IsOvernight])
    VALUES ('SHF_AC_GY', 1, '07:30:00', '11:30:00', 0),
           ('SHF_AC_GY', 2, '16:30:00', '20:30:00', 0);
END
GO

-- 2.13. Kỳ công tháng 11/2026 (Locked) & 12/2026 (Open), Lịch phân ca, Chấm công hôm nay (2026-12-30) & Bảng công
;WITH SrcAttP AS (
    SELECT 'AP_A_202612'  AS Id, 'CMP_A'  AS Cmp, N'Kỳ công Tháng 12/2026 - Công ty A'  AS Name, 2026 AS Yr, 12 AS Mo, CAST('2026-12-01' AS DATE) AS FDate, CAST('2026-12-31' AS DATE) AS TDate, 'Open'   AS St
    UNION ALL SELECT 'AP_A_202611',  'CMP_A',  N'Kỳ công Tháng 11/2026 - Công ty A',  2026, 11, '2026-11-01', '2026-11-30', 'Locked'
    UNION ALL SELECT 'AP_AB_202612', 'CMP_AB', N'Kỳ công Tháng 12/2026 - Công ty AB', 2026, 12, '2026-12-01', '2026-12-31', 'Open'
    UNION ALL SELECT 'AP_AC_202612', 'CMP_AC', N'Kỳ công Tháng 12/2026 - Công ty AC', 2026, 12, '2026-12-01', '2026-12-31', 'Open'
)
INSERT INTO [dbo].[AttendancePeriod] ([Id], [CompanyId], [PeriodName], [PeriodYear], [PeriodMonth], [FromDate], [ToDate], [Status], [IsDeleted])
SELECT s.Id, s.Cmp, s.Name, s.Yr, s.Mo, s.FDate, s.TDate, s.St, 0
FROM SrcAttP s
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[AttendancePeriod] a WHERE a.[Id] = s.Id);

-- Phân ca cho 3 ngày gần nhất (28, 29, 30/12/2026) cho toàn bộ nhân sự đang làm việc
;WITH Dates AS (
    SELECT CAST('2026-12-28' AS DATE) AS WDate
    UNION ALL SELECT CAST('2026-12-29' AS DATE)
    UNION ALL SELECT CAST('2026-12-30' AS DATE)
)
INSERT INTO [dbo].[EmployeeShiftSchedule] ([IdEmployee], [ShiftId], [WorkDate], [IsDayOff], [CompanyId], [IsDeleted])
SELECT e.[Id],
       CASE e.[CompanyId] WHEN 'CMP_A' THEN 'SHF_HC' WHEN 'CMP_AB' THEN 'SHF_AB_HC' ELSE 'SHF_AC_HC' END,
       d.WDate, 0, e.[CompanyId], 0
FROM [dbo].[EmployeeInformation] e
CROSS JOIN Dates d
WHERE e.[EmploymentStatus] IN ('Active', 'Probation')
  AND NOT EXISTS (SELECT 1 FROM [dbo].[EmployeeShiftSchedule] sc WHERE sc.[IdEmployee] = e.[Id] AND sc.[WorkDate] = d.WDate)
  -- Sửa: Chỉ phân ca khi ca làm việc tương ứng của công ty đã tồn tại.
  AND EXISTS (
        SELECT 1 FROM [dbo].[WorkShift] w
        WHERE w.[ShiftId] = CASE e.[CompanyId] WHEN 'CMP_A' THEN 'SHF_HC' WHEN 'CMP_AB' THEN 'SHF_AB_HC' ELSE 'SHF_AC_HC' END
  );

-- Nhật ký chấm công hôm nay (2026-12-30) và hôm qua (2026-12-29) để Dashboard có số liệu chấm công thực tế
;WITH SrcLog AS (
    -- CMP_A hôm nay 2026-12-30
    SELECT 'NVA001' AS Emp, 'SHF_HC' AS Shf, CAST('2026-12-30' AS DATE) AS WDate, CAST('2026-12-30 07:55:00' AS DATETIME2) AS CIn, CAST('2026-12-30 17:05:00' AS DATETIME2) AS COut, 0 AS Late, 8.0 AS Hrs, 1.0 AS WDay, 'Present' AS St, 'CMP_A' AS Cmp
    UNION ALL SELECT 'NVA002', 'SHF_HC', '2026-12-30', '2026-12-30 07:58:00', '2026-12-30 17:02:00', 0,  8.0, 1.0, 'Present', 'CMP_A'
    UNION ALL SELECT 'NVA003', 'SHF_HC', '2026-12-30', '2026-12-30 08:18:00', '2026-12-30 17:10:00', 18, 7.7, 1.0, 'Late',    'CMP_A'
    UNION ALL SELECT 'NVA004', 'SHF_HC', '2026-12-30', '2026-12-30 07:52:00', '2026-12-30 17:00:00', 0,  8.0, 1.0, 'Present', 'CMP_A'
    UNION ALL SELECT 'NVA005', 'SHF_HC', '2026-12-30', '2026-12-30 08:00:00', '2026-12-30 17:00:00', 0,  8.0, 1.0, 'Present', 'CMP_A'
    UNION ALL SELECT 'NVA006', 'SHF_HC', '2026-12-30', NULL,                  NULL,                  0,  0.0, 0.0, 'Leave',   'CMP_A'
    -- CMP_AB hôm nay 2026-12-30
    UNION ALL SELECT 'NV001',   'SHF_AB_HC', '2026-12-30', '2026-12-30 08:25:00', '2026-12-30 17:35:00', 0,  8.0, 1.0, 'Present', 'CMP_AB'
    UNION ALL SELECT 'NVAB001', 'SHF_AB_HC', '2026-12-30', '2026-12-30 08:20:00', '2026-12-30 17:40:00', 0,  8.0, 1.0, 'Present', 'CMP_AB'
    UNION ALL SELECT 'NVAB002', 'SHF_AB_HC', '2026-12-30', '2026-12-30 08:45:00', '2026-12-30 17:30:00', 15, 7.75,1.0, 'Late',    'CMP_AB'
    UNION ALL SELECT 'NVAB003', 'SHF_AB_HC', '2026-12-30', '2026-12-30 08:28:00', '2026-12-30 17:30:00', 0,  8.0, 1.0, 'Present', 'CMP_AB'
    UNION ALL SELECT 'NVAB004', 'SHF_AB_HC', '2026-12-30', '2026-12-30 08:30:00', '2026-12-30 17:30:00', 0,  8.0, 1.0, 'Present', 'CMP_AB'
    -- CMP_AC hôm nay 2026-12-30
    UNION ALL SELECT 'NVAC001', 'SHF_AC_HC', '2026-12-30', '2026-12-30 07:50:00', '2026-12-30 17:05:00', 0,  8.0, 1.0, 'Present', 'CMP_AC'
    UNION ALL SELECT 'NVAC002', 'SHF_AC_HC', '2026-12-30', '2026-12-30 08:12:00', '2026-12-30 17:00:00', 12, 7.8, 1.0, 'Late',    'CMP_AC'
    UNION ALL SELECT 'NVAC003', 'SHF_AC_HC', '2026-12-30', '2026-12-30 07:59:00', '2026-12-30 17:00:00', 0,  8.0, 1.0, 'Present', 'CMP_AC'
    -- Hôm qua 2026-12-29 (mẫu cho lịch sử chấm công)
    UNION ALL SELECT 'NVA001',  'SHF_HC',    '2026-12-29', '2026-12-29 07:56:00', '2026-12-29 17:04:00', 0,  8.0, 1.0, 'Present', 'CMP_A'
    UNION ALL SELECT 'NVA002',  'SHF_HC',    '2026-12-29', '2026-12-29 07:59:00', '2026-12-29 17:01:00', 0,  8.0, 1.0, 'Present', 'CMP_A'
    UNION ALL SELECT 'NV001',   'SHF_AB_HC', '2026-12-29', '2026-12-29 08:26:00', '2026-12-29 17:32:00', 0,  8.0, 1.0, 'Present', 'CMP_AB'
    UNION ALL SELECT 'NVAC001', 'SHF_AC_HC', '2026-12-29', '2026-12-29 07:54:00', '2026-12-29 17:02:00', 0,  8.0, 1.0, 'Present', 'CMP_AC'
)
INSERT INTO [dbo].[AttendanceLog] ([IdEmployee], [ShiftId], [WorkDate], [CheckInTime], [CheckOutTime], [CheckInMethod], [LateMinutes], [EarlyLeaveMinutes], [WorkedHours], [OvertimeHours], [NightHours], [WorkDayEarned], [AttendanceStatus], [CompanyId], [IsDeleted])
SELECT s.Emp, s.Shf, s.WDate, s.CIn, s.COut, 'FaceID', s.Late, 0, s.Hrs, 0, 0, s.WDay, s.St, s.Cmp, 0
FROM SrcLog s
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[AttendanceLog] l WHERE l.[IdEmployee] = s.Emp AND l.[WorkDate] = s.WDate)
  -- Sửa: Chỉ thêm nhật ký chấm công khi nhân sự và ca làm việc đã tồn tại.
  AND EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] e WHERE e.[Id] = s.Emp)
  AND EXISTS (SELECT 1 FROM [dbo].[WorkShift] w WHERE w.[ShiftId] = s.Shf);
GO


-- Bảng công tổng hợp tháng 12/2026 (Timesheet)
INSERT INTO [dbo].[Timesheet] ([IsOnly], [IdEmployee], [ShiftId], [WorkdayIn], [WorkdayOut], [WorkDay], [TotalWorkDay], [Absent], [Holiday], [UnpaidLeave], [OvertimeWeekdayHours], [OvertimeWeekendHours], [OvertimeHolidayHours], [NightShiftHours], [LateCount], [Date], [IsDeleted], [CompanyId])
SELECT ROW_NUMBER() OVER (ORDER BY e.[Id]) + 20261200,
       e.[Id],
       CASE e.[CompanyId] WHEN 'CMP_A' THEN 'SHF_HC' WHEN 'CMP_AB' THEN 'SHF_AB_HC' ELSE 'SHF_AC_HC' END,
       '2026-12-30 08:00:00', '2026-12-30 17:00:00',
       1.0, 21.5, 0, 0, 0, 2.0, 0, 0, 0, CASE WHEN e.[Id] IN ('NVA003','NVAB002','NVAC002') THEN 1 ELSE 0 END,
       '2026-12-30', 0, e.[CompanyId]
FROM [dbo].[EmployeeInformation] e
WHERE e.[EmploymentStatus] IN ('Active', 'Probation')
  AND NOT EXISTS (SELECT 1 FROM [dbo].[Timesheet] ts WHERE ts.[IdEmployee] = e.[Id] AND ts.[Date] = '2026-12-30')
  -- Sửa: Chỉ thêm bảng công khi ca làm việc tương ứng đã tồn tại.
  AND EXISTS (
        SELECT 1 FROM [dbo].[WorkShift] w
        WHERE w.[ShiftId] = CASE e.[CompanyId] WHEN 'CMP_A' THEN 'SHF_HC' WHEN 'CMP_AB' THEN 'SHF_AB_HC' ELSE 'SHF_AC_HC' END
  );
GO

-- 2.14. Đơn từ chấm công (AttendanceRequest) — ĐỦ CẢ 10 LOẠI ĐƠN!
;WITH SrcReq AS (
    SELECT 'CMP_A'  AS Cmp, 'NVA006'  AS Emp, 'LEAVE'              AS RType, 'LV_AL' AS LType, CAST('2026-12-29 08:00:00' AS DATETIME2) AS FDT, CAST('2026-12-31 17:00:00' AS DATETIME2) AS TDT, 24.0 AS Hrs, 3.0 AS Days, NULL AS Loc, N'Nghỉ phép năm về quê giải quyết việc gia đình'              AS Reason, 'Approved' AS St, 'AP_A_202612'  AS PId
    UNION ALL SELECT 'CMP_A',  'NVA003',  'OVERTIME',          NULL,    '2026-12-28 18:00:00', '2026-12-28 21:00:00', 3.0,  0.0, N'Văn phòng Q1', N'Tăng ca chốt sổ bảng lương và quyết toán thuế TNCN tháng 12',  'Pending',  'AP_A_202612'
    UNION ALL SELECT 'CMP_A',  'NVA003',  'LATE_ARRIVAL',      NULL,    '2026-12-30 08:00:00', '2026-12-30 08:30:00', 0.5,  0.0, NULL,            N'Xin đi muộn 30 phút do đưa con đi khám sức khỏe',             'Pending',  'AP_A_202612'
    UNION ALL SELECT 'CMP_A',  'NVA004',  'EARLY_LEAVE',       NULL,    '2026-12-29 16:00:00', '2026-12-29 17:00:00', 1.0,  0.0, NULL,            N'Xin về sớm 1 giờ để hoàn tất thủ tục giấy khám sức khỏe',     'Approved', 'AP_A_202612'
    UNION ALL SELECT 'CMP_A',  'NVA005',  'ONLINE_WFH',        NULL,    '2026-12-31 08:00:00', '2026-12-31 17:00:00', 8.0,  1.0, N'Tại nhà',      N'Làm việc từ xa tổng hợp báo cáo kiểm toán cuối năm 2026',     'Pending',  'AP_A_202612'
    UNION ALL SELECT 'CMP_A',  'NVA002',  'BUSINESS_TRIP',     NULL,    '2026-12-26 08:00:00', '2026-12-27 17:00:00', 16.0, 2.0, N'TP. Đà Nẵng',  N'Công tác rà soát quy trình nhân sự tại Công ty con AC',       'Approved', 'AP_A_202612'
    UNION ALL SELECT 'CMP_AB', 'NV001',   'ATTENDANCE_CONFIRM',NULL,    '2026-12-28 08:30:00', '2026-12-28 17:30:00', 8.0,  1.0, N'Khu CNC',      N'Quên chấm công vào buổi sáng do máy FaceID bảo trì',          'Pending',  'AP_AB_202612'
    UNION ALL SELECT 'CMP_AB', 'NVAB002', 'ROTATIONAL_LEAVE',  'LV_AL', '2026-12-31 08:30:00', '2026-12-31 17:30:00', 8.0,  1.0, NULL,            N'Nghỉ luân phiên sau đợt trực phát hành bản cập nhật Q4',       'Approved', 'AP_AB_202612'
    UNION ALL SELECT 'CMP_AC', 'NVAC004', 'RESIGNATION',       NULL,    '2026-12-01 08:00:00', '2026-12-31 17:00:00', 0.0,  0.0, NULL,            N'Đơn xin nghỉ việc theo nguyện vọng cá nhân, đã bàn giao đủ',  'Approved', 'AP_AC_202612'
    UNION ALL SELECT 'CMP_AC', 'NVAC002', 'WORK_SUSPENSION',   NULL,    '2027-01-05 08:00:00', '2027-01-12 17:00:00', 48.0, 6.0, NULL,            N'Đề nghị tạm hoãn hợp đồng 1 tuần để thi cao học',             'Pending',  'AP_AC_202612'
)
INSERT INTO [dbo].[AttendanceRequest] ([CompanyId], [IdEmployee], [RequestType], [LeaveTypeId], [FromDateTime], [ToDateTime], [DurationHours], [TotalDays], [Location], [Reason], [Status], [PeriodId], [IsDeleted])
SELECT s.Cmp, s.Emp, s.RType, s.LType, s.FDT, s.TDT, s.Hrs, s.Days, s.Loc, s.Reason, s.St, s.PId, 0
FROM SrcReq s
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[AttendanceRequest] r WHERE r.[IdEmployee] = s.Emp AND r.[RequestType] = s.RType AND r.[FromDateTime] = s.FDT)
  -- Sửa: Chỉ thêm đơn từ khi nhân sự đã tồn tại, và kỳ công/loại phép nếu có cũng phải tồn tại.
  AND EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] e WHERE e.[Id] = s.Emp)
  AND (s.PId IS NULL OR EXISTS (SELECT 1 FROM [dbo].[AttendancePeriod] ap WHERE ap.[Id] = s.PId))
  AND (s.LType IS NULL OR EXISTS (SELECT 1 FROM [dbo].[LeaveType] lt WHERE lt.[LeaveTypeId] = s.LType));
GO

-- 2.15. Vi phạm kỷ luật & Khiếu nại (ViolationType, EmployeeViolation, EmployeeViolationAppeal)
;WITH SrcVT AS (
    SELECT 'VT_A_LATE'  AS Id, 'CMP_A'  AS Cmp, 'VP-DIMUON' AS Code, N'Đi làm muộn quá 15 phút không báo trước' AS Name, 1 AS Sev, 100000 AS Pen, 0.5 AS Kpi
    UNION ALL SELECT 'VT_A_SEC',  'CMP_A',  'VP-BAOMAT', N'Vi phạm quy định bảo mật tài liệu nội bộ', 3, 500000, 2.0
    UNION ALL SELECT 'VT_AB_SLA', 'CMP_AB', 'VP-SLA',    N'Chậm bàn giao sprint không báo trước',     2, 300000, 1.0
    UNION ALL SELECT 'VT_AC_OPS', 'CMP_AC', 'VP-VANHANH',N'Thiếu biên bản bàn giao ca vận hành',      2, 200000, 1.0
)
INSERT INTO [dbo].[ViolationType] ([Id], [CompanyId], [Code], [DisplayName], [SeverityLevel], [DefaultPenaltyAmount], [DefaultKpiPenaltyPoints], [IsDeleted])
SELECT s.Id, s.Cmp, s.Code, s.Name, s.Sev, s.Pen, s.Kpi, 0
FROM SrcVT s
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[ViolationType] v WHERE v.[Id] = s.Id);

;WITH SrcViol AS (
    SELECT 'CMP_A'  AS Cmp, 'NVA003'  AS Emp, 'VT_A_LATE'  AS VT, CAST('2026-12-18' AS DATE) AS VDate, N'Đi muộn 25 phút ngày 18/12 không gửi đơn trước' AS Descr, 100000 AS Pen, 0.5 AS Kpi, 'Pending'  AS St
    UNION ALL SELECT 'CMP_A',  'NVA004',  'VT_A_LATE',  '2026-12-12', N'Đi muộn 20 phút trong thời gian thử việc',        100000, 0.5, 'Approved'
    UNION ALL SELECT 'CMP_AB', 'NVAB002', 'VT_AB_SLA',  '2026-12-20', N'Báo cáo kiểm thử bản build 12.2 chậm 4 giờ',      300000, 1.0, 'Pending'
    UNION ALL SELECT 'CMP_AC', 'NVAC002', 'VT_AC_OPS',  '2026-12-19', N'Chưa ký xác nhận sổ bàn giao ca chiều',           200000, 1.0, 'Pending'
)
INSERT INTO [dbo].[EmployeeViolation] ([CompanyId], [IdEmployee], [IdViolationType], [ViolationDate], [Description], [PenaltyAmount], [KpiPenaltyPoints], [ApprovalStatus], [IsDeleted])
SELECT s.Cmp, s.Emp, s.VT, s.VDate, s.Descr, s.Pen, s.Kpi, s.St, 0
FROM SrcViol s
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[EmployeeViolation] v WHERE v.[IdEmployee] = s.Emp AND v.[ViolationDate] = s.VDate AND v.[IdViolationType] = s.VT)
  -- Sửa: Chỉ thêm vi phạm khi nhân sự và loại vi phạm đã tồn tại.
  AND EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] e WHERE e.[Id] = s.Emp)
  AND EXISTS (SELECT 1 FROM [dbo].[ViolationType] vt WHERE vt.[Id] = s.VT);

-- Khiếu nại vi phạm mẫu
INSERT INTO [dbo].[EmployeeViolationAppeal] ([CompanyId], [ViolationId], [IdEmployee], [AppealReason], [Status], [IsDeleted])
SELECT v.[CompanyId], v.[Id], v.[IdEmployee], N'Em đã báo qua nhóm chat nội bộ do kẹt xe ngập nước sáng 18/12, kính mong phòng HCNS xem xét.', 'Submitted', 0
FROM [dbo].[EmployeeViolation] v
WHERE v.[IdEmployee] = 'NVA003' AND v.[ViolationDate] = '2026-12-18'
  AND NOT EXISTS (SELECT 1 FROM [dbo].[EmployeeViolationAppeal] a WHERE a.[ViolationId] = v.[Id]);
GO

-- 2.16. Khen thưởng (RewardType & EmployeeReward)
;WITH SrcRT AS (
    SELECT 'RT_A_STAR'  AS Id, 'CMP_A'  AS Cmp, 'KT-XUATSAC' AS Code, N'Nhân viên xuất sắc tháng' AS Name, 2000000 AS Bonus, 1.0 AS Kpi
    UNION ALL SELECT 'RT_AB_INNO', 'CMP_AB', 'KT-SANGKIEN', N'Sáng kiến tối ưu hiệu năng hệ thống', 3000000, 1.5
    UNION ALL SELECT 'RT_AC_CSKH', 'CMP_AC', 'KT-CSKH',     N'Dịch vụ khách hàng tiêu biểu quý IV', 1500000, 1.0
)
INSERT INTO [dbo].[RewardType] ([Id], [CompanyId], [Code], [DisplayName], [DefaultBonusAmount], [DefaultKpiBonusPoints], [IsDeleted])
SELECT s.Id, s.Cmp, s.Code, s.Name, s.Bonus, s.Kpi, 0
FROM SrcRT s
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[RewardType] r WHERE r.[Id] = s.Id);

;WITH SrcRew AS (
    SELECT 'CMP_A'  AS Cmp, 'NVA002'  AS Emp, 'RT_A_STAR'  AS RT, CAST('2026-12-25' AS DATE) AS RDate, N'Hoàn thành chuẩn hóa hồ sơ nhân sự toàn Tập đoàn' AS Reason, 2000000 AS Bonus, 1.0 AS Kpi, 'Approved' AS St
    UNION ALL SELECT 'CMP_AB', 'NVAB001', 'RT_AB_INNO', '2026-12-26', N'Tối ưu thời gian phản hồi API giảm 45%', 3000000, 1.5, 'Approved'
    UNION ALL SELECT 'CMP_AC', 'NVAC001', 'RT_AC_CSKH', '2026-12-27', N'Đạt tỷ lệ hài lòng khách hàng 98,5% quý IV', 1500000, 1.0, 'Pending'
)
INSERT INTO [dbo].[EmployeeReward] ([CompanyId], [IdEmployee], [IdRewardType], [RewardDate], [Reason], [BonusAmount], [KpiBonusPoints], [ApprovalStatus], [IsDeleted])
SELECT s.Cmp, s.Emp, s.RT, s.RDate, s.Reason, s.Bonus, s.Kpi, s.St, 0
FROM SrcRew s
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[EmployeeReward] r WHERE r.[IdEmployee] = s.Emp AND r.[RewardDate] = s.RDate AND r.[IdRewardType] = s.RT)
  -- Sửa: Chỉ thêm khen thưởng khi nhân sự và loại khen thưởng đã tồn tại.
  AND EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] e WHERE e.[Id] = s.Emp)
  AND EXISTS (SELECT 1 FROM [dbo].[RewardType] rt WHERE rt.[Id] = s.RT);
GO

-- 2.17. Tài sản cấp phát (CompanyAsset & EmployeeAssetAssignment)
;WITH SrcAsset AS (
    SELECT 'AST_A_001'  AS Id, 'CMP_A'  AS Cmp, 'TS-A-LAP01'  AS Code, N'Laptop ThinkPad X1 Carbon Gen 12' AS Name, N'Laptop'   AS Cat, 'SN-TPX1-202601' AS Ser, CAST('2026-01-15' AS DATE) AS PDate, 'Assigned'  AS St
    UNION ALL SELECT 'AST_A_002',  'CMP_A',  'TS-A-MON01',  N'Màn hình Dell UltraSharp 27 inch', N'Màn hình', 'SN-DELL-202602', '2026-02-01', 'Available'
    UNION ALL SELECT 'AST_AB_001', 'CMP_AB', 'TS-AB-LAP01', N'MacBook Pro 14 M4 Pro 32GB',       N'Laptop',   'SN-MBP14-20261', '2026-03-10', 'Assigned'
    UNION ALL SELECT 'AST_AC_001', 'CMP_AC', 'TS-AC-TAB01', N'Máy tính bảng kiểm kho Samsung',   N'Thiết bị', 'SN-SGTAB-20261', '2026-04-05', 'Assigned'
)
INSERT INTO [dbo].[CompanyAsset] ([Id], [CompanyId], [AssetCode], [DisplayName], [Category], [SerialNumber], [PurchaseDate], [AssetStatus], [IsDeleted])
SELECT s.Id, s.Cmp, s.Code, s.Name, s.Cat, s.Ser, s.PDate, s.St, 0
FROM SrcAsset s
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[CompanyAsset] a WHERE a.[Id] = s.Id);

;WITH SrcAsgn AS (
    SELECT 'CMP_A'  AS Cmp, 'AST_A_001'  AS Ast, 'NVA002'  AS Emp, CAST('2026-02-01' AS DATE) AS ADate, N'Mới 100%, đủ sạc và túi chống sốc' AS Cond, 'Assigned' AS St
    UNION ALL SELECT 'CMP_AB', 'AST_AB_001', 'NVAB001', '2026-03-15', N'Mới 100%, nguyên hộp', 'Assigned'
    UNION ALL SELECT 'CMP_AC', 'AST_AC_001', 'NVAC001', '2026-04-10', N'Hoạt động tốt, kèm bao da', 'Assigned'
)
INSERT INTO [dbo].[EmployeeAssetAssignment] ([CompanyId], [IdAsset], [IdEmployee], [AssignedDate], [ConditionOnAssign], [Status], [IsDeleted])
SELECT s.Cmp, s.Ast, s.Emp, s.ADate, s.Cond, s.St, 0
FROM SrcAsgn s
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[EmployeeAssetAssignment] x WHERE x.[IdAsset] = s.Ast AND x.[IdEmployee] = s.Emp)
  -- Sửa: Chỉ cấp phát tài sản khi nhân sự và tài sản đã tồn tại.
  AND EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] e WHERE e.[Id] = s.Emp)
  AND EXISTS (SELECT 1 FROM [dbo].[CompanyAsset] a WHERE a.[Id] = s.Ast);
GO

-- 2.18. Đào tạo (TrainingCourse & TrainingEnrollment)
;WITH SrcCourse AS (
    SELECT 'TRN_A_001'  AS Id, 'CMP_A'  AS Cmp, 'DT-ATLD-2026' AS Code, N'An toàn lao động & Bảo mật thông tin 2026' AS Name, N'Trung tâm Đào tạo Contellation' AS Trainer, CAST('2026-12-10' AS DATE) AS SDate, CAST('2026-12-20' AS DATE) AS EDate, 'Completed' AS St
    UNION ALL SELECT 'TRN_AB_001', 'CMP_AB', 'DT-NET-2026',  N'Kiến trúc Clean .NET & Tối ưu SQL Server',   N'Hoàng Đức Thắng', '2026-12-15', '2027-01-10', 'InProgress'
    UNION ALL SELECT 'TRN_AC_001', 'CMP_AC', 'DT-CSKH-2026', N'Kỹ năng chăm sóc khách hàng đa kênh',        N'Trịnh Minh Tuấn', '2026-12-18', '2026-12-30', 'InProgress'
)
INSERT INTO [dbo].[TrainingCourse] ([Id], [CompanyId], [CourseCode], [DisplayName], [Trainer], [StartDate], [EndDate], [Status], [IsDeleted])
SELECT s.Id, s.Cmp, s.Code, s.Name, s.Trainer, s.SDate, s.EDate, s.St, 0
FROM SrcCourse s
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[TrainingCourse] t WHERE t.[Id] = s.Id);

;WITH SrcEnr AS (
    SELECT 'CMP_A'  AS Cmp, 'TRN_A_001'  AS CId, 'NVA002'  AS Emp, 'Completed'  AS St, 9.5 AS Score, CAST(1 AS BIT) AS Cert
    UNION ALL SELECT 'CMP_A',  'TRN_A_001',  'NVA004',  'Completed',  8.8, 1
    UNION ALL SELECT 'CMP_AB', 'TRN_AB_001', 'NV001',   'Enrolled',   NULL, 0
    UNION ALL SELECT 'CMP_AB', 'TRN_AB_001', 'NVAB003', 'Enrolled',   NULL, 0
    UNION ALL SELECT 'CMP_AC', 'TRN_AC_001', 'NVAC002', 'Enrolled',   NULL, 0
)
INSERT INTO [dbo].[TrainingEnrollment] ([CompanyId], [IdCourse], [IdEmployee], [EnrollmentStatus], [Score], [CertificateIssued], [IsDeleted])
SELECT s.Cmp, s.CId, s.Emp, s.St, s.Score, s.Cert, 0
FROM SrcEnr s
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[TrainingEnrollment] e WHERE e.[IdCourse] = s.CId AND e.[IdEmployee] = s.Emp)
  -- Sửa: Chỉ ghi danh đào tạo khi nhân sự và khóa học đã tồn tại.
  AND EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] emp WHERE emp.[Id] = s.Emp)
  AND EXISTS (SELECT 1 FROM [dbo].[TrainingCourse] tc WHERE tc.[Id] = s.CId);
GO

-- 2.19. Công việc To-do Task (3 bước: Assigned -> Testing -> Completed)
;WITH SrcTask AS (
    SELECT 'b0000000-0000-4000-8000-000000000001' AS TId, 'TSK-A-001'  AS Code, N'Hoàn thiện báo cáo quyết toán lương tháng 12/2026' AS Title, 'NVA001' AS ByEmp, 'NVA003'  AS ToEmp, 'PB_A_TCKT' AS Dept, 1 AS Prio, 2.0 AS Wt, 'Testing'   AS St, 'NVA005' AS Tester, NULL AS Score, 'CMP_A'  AS Cmp
    UNION ALL SELECT 'b0000000-0000-4000-8000-000000000002', 'TSK-A-002',  N'Rà soát hồ sơ giấy tờ thử việc tháng 12',          'NVA001', 'NVA002',  'PB_A_HCNS', 2, 1.5, 'Assigned',  NULL,     NULL, 'CMP_A'
    UNION ALL SELECT 'b0000000-0000-4000-8000-000000000003', 'TSK-A-003',  N'Triển khai sao lưu dữ liệu cuối năm',              'NVA002', 'NVA004',  'PB_A_IT',   2, 1.0, 'Completed', 'NVA001', 9.0,  'CMP_A'
    UNION ALL SELECT 'b0000000-0000-4000-8000-000000000004', 'TSK-AB-001', N'Tối ưu màn hình 02.1 Danh sách nhân sự WPF',       'NVAB001','NV001',   'PB_AB_DEV', 1, 2.0, 'Testing',   'NVAB002',NULL, 'CMP_AB'
    UNION ALL SELECT 'b0000000-0000-4000-8000-000000000005', 'TSK-AB-002', N'Viết kịch bản kiểm thử chấm công ca gãy',          'NVAB001','NVAB002', 'PB_AB_QA',  2, 1.5, 'Completed', 'NVAB001',9.2,  'CMP_AB'
    UNION ALL SELECT 'b0000000-0000-4000-8000-000000000006', 'TSK-AC-001', N'Tổng hợp chỉ số SLA giao nhận tháng 12',           'NVAC001','NVAC002', 'PB_AC_OPS', 2, 1.5, 'Assigned',  NULL,     NULL, 'CMP_AC'
)
INSERT INTO [dbo].[TodoTask]
    ([TaskId], [TaskCode], [Title], [AssignedByEmployeeId], [AssignedToEmployeeId], [AssignedDepartmentId],
     [HierarchyLevel], [Priority], [Weight], [Status], [TesterEmployeeId], [Score10], [StartDate], [DueDate], [CompanyId], [IsDeleted])
SELECT CAST(s.TId AS UNIQUEIDENTIFIER), s.Code, s.Title, s.ByEmp, s.ToEmp, s.Dept,
       2, s.Prio, s.Wt, s.St, s.Tester, s.Score, '2026-12-20', '2026-12-31', s.Cmp, 0
FROM SrcTask s
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[TodoTask] t WHERE t.[TaskCode] = s.Code)
  -- Sửa: Chỉ thêm công việc khi người giao, người nhận, người kiểm thử (nếu có) và phòng ban đã tồn tại.
  AND EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] e WHERE e.[Id] = s.ByEmp)
  AND EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] e WHERE e.[Id] = s.ToEmp)
  AND (s.Tester IS NULL OR EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] e WHERE e.[Id] = s.Tester))
  AND (s.Dept IS NULL OR EXISTS (SELECT 1 FROM [dbo].[Department] d WHERE d.[Id] = s.Dept));
GO

-- 2.20. Kỳ lương, Bảng lương chuẩn VN & KPI Tháng 12/2026 (PayrollPeriod, Pay, PayrollDetail, EmployeeKpiSummary)
;WITH SrcPP AS (
    SELECT 'PP202612' AS Id, 2026 AS Yr, 12 AS Mo, CAST('2026-12-01' AS DATE) AS FDate, CAST('2026-12-31' AS DATE) AS TDate, 22.0 AS Days, 'Calculated' AS St, 'CMP_A' AS Cmp
    UNION ALL SELECT 'PP202611', 2026, 11, '2026-11-01', '2026-11-30', 21.0, 'Paid', 'CMP_A'
)
INSERT INTO [dbo].[PayrollPeriod] ([PeriodId], [YearNum], [MonthNum], [FromDate], [ToDate], [StandardWorkDays], [Status], [CompanyId])
SELECT s.Id, s.Yr, s.Mo, s.FDate, s.TDate, s.Days, s.St, s.Cmp
FROM SrcPP s
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[PayrollPeriod] p WHERE p.[PeriodId] = s.Id)
  -- Sửa: Không thêm kỳ lương nếu tháng/năm đó đã có kỳ khác, tránh lỗi UNIQUE UQ_PayrollPeriod_YM.
  AND NOT EXISTS (SELECT 1 FROM [dbo].[PayrollPeriod] p WHERE p.[YearNum] = s.Yr AND p.[MonthNum] = s.Mo);

-- Bảng lương mẫu chuẩn Việt Nam (BHXH 8%, BHYT 1.5%, BHTN 1%, giảm trừ bản thân 11tr + NPT 4.4tr)
;WITH SrcPay AS (
    SELECT 'PAY-2612-NVA001'  AS Id, 'PP202612'  AS PId, 'NVA001'  AS Emp, 48000000 AS Base, 36000000 AS Ins, 22.0 AS WD, 5000000 AS KpiB, 53000000 AS Gross, 2880000 AS BHXH, 540000 AS BHYT, 360000 AS BHTN, 11000000 AS PDed, 8800000 AS DDed, 29420000 AS TaxInc, 4134000 AS PIT, 45086000 AS Net, 'CMP_A'  AS Cmp
    UNION ALL SELECT 'PAY-2612-NVA002',  'PP202612',  'NVA002',  28000000, 24000000, 22.0, 3500000, 31500000, 1920000, 360000, 240000, 11000000, 4400000, 13580000, 1287000, 27693000, 'CMP_A'
    UNION ALL SELECT 'PAY-2612-NVA003',  'PP202612',  'NVA003',  22000000, 20000000, 22.0, 2500000, 24500000, 1600000, 300000, 200000, 11000000, 4400000,  7000000,  450000, 21950000, 'CMP_A'
    UNION ALL SELECT 'PAY-2612-NVA005',  'PP202612',  'NVA005',  30000000, 26000000, 22.0, 3000000, 33000000, 2080000, 390000, 260000, 11000000, 8800000, 10470000,  820500, 29449500, 'CMP_A'
    UNION ALL SELECT 'PAY-2612-NV001',   'PP202612', 'NV001',   20000000, 18000000, 22.0, 2000000, 22000000, 1440000, 270000, 180000, 11000000,       0,  9110000,  661000, 19449000, 'CMP_AB'
    UNION ALL SELECT 'PAY-2612-NVAB001', 'PP202612', 'NVAB001', 35000000, 30000000, 22.0, 4500000, 39500000, 2400000, 450000, 300000, 11000000, 8800000, 16550000, 1732500, 34617500, 'CMP_AB'
    UNION ALL SELECT 'PAY-2612-NVAB002', 'PP202612', 'NVAB002', 26000000, 22000000, 22.0, 3200000, 29200000, 1760000, 330000, 220000, 11000000, 4400000, 11490000,  973500, 25916500, 'CMP_AB'
    UNION ALL SELECT 'PAY-2612-NVAC001', 'PP202612', 'NVAC001', 32000000, 28000000, 26.0, 3500000, 35500000, 2240000, 420000, 280000, 11000000, 8800000, 12760000, 1164000, 31396000, 'CMP_AC'
    UNION ALL SELECT 'PAY-2612-NVAC002', 'PP202612', 'NVAC002', 16000000, 14000000, 26.0, 1500000, 17500000, 1120000, 210000, 140000, 11000000,       0,  5030000,  253000, 15777000, 'CMP_AC'
)
INSERT INTO [dbo].[Pay]
    ([Id], [PeriodId], [IdEmployee], [BaseSalary], [InsuranceSalary], [TotalWorkDay], [ActualBasePay], [OvertimePay],
     [Allowance], [NonTaxableAllowance], [Bonus], [KpiBonus], [GrossSalary], [SocialInsurance], [HealthInsurance],
     [UnemploymentInsurance], [PersonalDeduction], [DependentDeduction], [TaxableIncome], [PIT], [OtherDeduction],
     [NetSalary], [PayrollStatus], [Date], [IsDeleted], [CompanyId])
SELECT s.Id,
       -- Sửa: Nếu kỳ PP202612 không có nhưng tháng 12/2026 đã có kỳ khác, gắn bảng lương vào kỳ đang có để không lỗi khóa ngoại và vẫn có dữ liệu lương.
       COALESCE(
           (SELECT pp.[PeriodId] FROM [dbo].[PayrollPeriod] pp WHERE pp.[PeriodId] = s.PId),
           (SELECT TOP 1 pp.[PeriodId] FROM [dbo].[PayrollPeriod] pp WHERE pp.[YearNum] = 2026 AND pp.[MonthNum] = 12)
       ),
       s.Emp, s.Base, s.Ins, s.WD, s.Base, 0, 0, 0, 0, s.KpiB, s.Gross, s.BHXH, s.BHYT, s.BHTN,
       s.PDed, s.DDed, s.TaxInc, s.PIT, 0, s.Net, 'Calculated', '2026-12-30', 0, s.Cmp
FROM SrcPay s
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[Pay] p WHERE p.[Id] = s.Id)
  -- Sửa: Chỉ thêm bảng lương khi nhân sự đã tồn tại và tìm được kỳ lương tháng 12/2026.
  AND EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] e WHERE e.[Id] = s.Emp)
  AND COALESCE(
           (SELECT pp.[PeriodId] FROM [dbo].[PayrollPeriod] pp WHERE pp.[PeriodId] = s.PId),
           (SELECT TOP 1 pp.[PeriodId] FROM [dbo].[PayrollPeriod] pp WHERE pp.[YearNum] = 2026 AND pp.[MonthNum] = 12)
      ) IS NOT NULL;

-- Tổng hợp KPI tháng 12/2026
;WITH SrcKpi AS (
    SELECT 'PP202612'  AS PId, 'NVA001'  AS Emp, 4 AS Tot, 4 AS Comp, 4 AS OnT, 6.0 AS Wt, 9.2 AS Sc, 'A' AS Gr, 1.10 AS Rate, 5000000 AS Amt, 'CMP_A'  AS Cmp
    UNION ALL SELECT 'PP202612',  'NVA002',  5, 4, 4, 7.0, 8.8, 'A', 1.05, 3500000, 'CMP_A'
    UNION ALL SELECT 'PP202612',  'NVA003',  4, 3, 3, 5.5, 8.4, 'B', 1.00, 2500000, 'CMP_A'
    UNION ALL SELECT 'PP202612', 'NV001',   4, 3, 3, 6.0, 8.6, 'A', 1.00, 2000000, 'CMP_AB'
    UNION ALL SELECT 'PP202612', 'NVAB001', 5, 5, 5, 8.0, 9.4, 'A', 1.15, 4500000, 'CMP_AB'
    UNION ALL SELECT 'PP202612', 'NVAB002', 4, 4, 3, 6.0, 8.9, 'A', 1.05, 3200000, 'CMP_AB'
    UNION ALL SELECT 'PP202612', 'NVAC001', 4, 4, 4, 6.5, 9.0, 'A', 1.10, 3500000, 'CMP_AC'
    UNION ALL SELECT 'PP202612', 'NVAC002', 3, 3, 2, 4.5, 8.2, 'B', 0.95, 1500000, 'CMP_AC'
)
INSERT INTO [dbo].[EmployeeKpiSummary]
    ([PeriodId], [IdEmployee], [TotalTasks], [CompletedTasks], [OnTimeTasks], [TotalWeight], [KpiScore10], [KpiGrade], [KpiBonusRate], [KpiBonusAmount], [CompanyId])
SELECT
       -- Sửa: Dùng kỳ lương tháng 12/2026 đang có nếu mã PP202612 không tồn tại, để KPI không bị lỗi khóa ngoại.
       COALESCE(
           (SELECT pp.[PeriodId] FROM [dbo].[PayrollPeriod] pp WHERE pp.[PeriodId] = s.PId),
           (SELECT TOP 1 pp.[PeriodId] FROM [dbo].[PayrollPeriod] pp WHERE pp.[YearNum] = 2026 AND pp.[MonthNum] = 12)
       ),
       s.Emp, s.Tot, s.Comp, s.OnT, s.Wt, s.Sc, s.Gr, s.Rate, s.Amt, s.Cmp
FROM SrcKpi s
WHERE NOT EXISTS (
        SELECT 1 FROM [dbo].[EmployeeKpiSummary] k
        WHERE k.[IdEmployee] = s.Emp
          AND k.[PeriodId] = COALESCE(
                (SELECT pp.[PeriodId] FROM [dbo].[PayrollPeriod] pp WHERE pp.[PeriodId] = s.PId),
                (SELECT TOP 1 pp.[PeriodId] FROM [dbo].[PayrollPeriod] pp WHERE pp.[YearNum] = 2026 AND pp.[MonthNum] = 12)
          )
      )
  -- Sửa: Chỉ thêm KPI khi nhân sự đã tồn tại và tìm được kỳ lương tháng 12/2026.
  AND EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] e WHERE e.[Id] = s.Emp)
  AND COALESCE(
           (SELECT pp.[PeriodId] FROM [dbo].[PayrollPeriod] pp WHERE pp.[PeriodId] = s.PId),
           (SELECT TOP 1 pp.[PeriodId] FROM [dbo].[PayrollPeriod] pp WHERE pp.[YearNum] = 2026 AND pp.[MonthNum] = 12)
      ) IS NOT NULL;
GO

-- 2.21. Thông báo nội bộ (InternalAnnouncement)
;WITH SrcAnn AS (
    SELECT 'CMP_A'  AS Cmp, N'Lịch nghỉ Tết Dương lịch 2027 và chốt công tháng 12/2026' AS Title, N'Đề nghị toàn thể CBNV hoàn tất gửi đơn từ chấm công trước 17:00 ngày 31/12/2026 để phòng HCNS chốt lương.' AS Body, 'High'   AS Prio, CAST(1 AS BIT) AS Pin
    UNION ALL SELECT 'CMP_AB', N'Thông báo phát hành bản cập nhật Contellation HRM Q4/2026', N'Nhóm Kỹ thuật và QA phối hợp hoàn tất kiểm thử hồi quy trước 15:00 ngày 31/12/2026.', 'Normal', 1
    UNION ALL SELECT 'CMP_AC', N'Kế hoạch trực vận hành dịp lễ Tết Dương lịch 2027',        N'Phòng Vận hành bố trí ca gãy và gửi danh sách trực về Ban Giám đốc trước ngày 30/12/2026.', 'High', 1
)
INSERT INTO [dbo].[InternalAnnouncement] ([CompanyId], [Title], [Content], [Priority], [PublishedBy], [IsPinned], [IsDeleted])
SELECT s.Cmp, s.Title, s.Body, s.Prio, 'admin', s.Pin, 0
FROM SrcAnn s
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[InternalAnnouncement] a WHERE a.[CompanyId] = s.Cmp AND a.[Title] = s.Title);
GO

-- 2.22. Nhắn tin nội bộ (ChatConversation, ChatParticipant, ChatMessage) cho cả 3 công ty (CMP_A, CMP_AB, CMP_AC)
-- Thêm mới: Bổ sung dữ liệu hội thoại và tin nhắn mẫu cho màn hình 06.2 Nhắn tin nội bộ (chạy lại nhiều lần không trùng).
DECLARE @ConvA1  UNIQUEIDENTIFIER = 'c0000000-0000-4000-8000-000000000001';
DECLARE @ConvA2  UNIQUEIDENTIFIER = 'c0000000-0000-4000-8000-000000000002';
DECLARE @ConvAB1 UNIQUEIDENTIFIER = 'c0000000-0000-4000-8000-000000000003';
DECLARE @ConvAC1 UNIQUEIDENTIFIER = 'c0000000-0000-4000-8000-000000000004';

IF NOT EXISTS (SELECT 1 FROM [dbo].[ChatConversation] WHERE [ConversationId] = @ConvA1)
   AND EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] WHERE [Id] = 'NVA001')
BEGIN
    INSERT INTO [dbo].[ChatConversation] ([ConversationId], [CompanyId], [ConversationType], [Title], [CreatedBy], [CreateTime], [IsArchived])
    VALUES (@ConvA1, 'CMP_A', 'Group', N'Nhóm HCNS & Tính lương Tháng 12', 'NVA001', DATEADD(HOUR, -18, GETDATE()), 0);
END;

IF NOT EXISTS (SELECT 1 FROM [dbo].[ChatConversation] WHERE [ConversationId] = @ConvA2)
   AND EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] WHERE [Id] = 'NVA001')
BEGIN
    INSERT INTO [dbo].[ChatConversation] ([ConversationId], [CompanyId], [ConversationType], [Title], [CreatedBy], [CreateTime], [IsArchived])
    VALUES (@ConvA2, 'CMP_A', 'Direct', N'Trao đổi chốt KPI cuối năm', 'NVA001', DATEADD(HOUR, -10, GETDATE()), 0);
END;

IF NOT EXISTS (SELECT 1 FROM [dbo].[ChatConversation] WHERE [ConversationId] = @ConvAB1)
   AND EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] WHERE [Id] = 'NVAB001')
BEGIN
    INSERT INTO [dbo].[ChatConversation] ([ConversationId], [CompanyId], [ConversationType], [Title], [CreatedBy], [CreateTime], [IsArchived])
    VALUES (@ConvAB1, 'CMP_AB', 'Group', N'Nhóm Kỹ thuật Công ty AB - Release Q4', 'NVAB001', DATEADD(HOUR, -8, GETDATE()), 0);
END;

IF NOT EXISTS (SELECT 1 FROM [dbo].[ChatConversation] WHERE [ConversationId] = @ConvAC1)
   AND EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] WHERE [Id] = 'NVAC001')
BEGIN
    INSERT INTO [dbo].[ChatConversation] ([ConversationId], [CompanyId], [ConversationType], [Title], [CreatedBy], [CreateTime], [IsArchived])
    VALUES (@ConvAC1, 'CMP_AC', 'Group', N'Kênh Vận hành Công ty AC - Trực lễ 2027', 'NVAC001', DATEADD(HOUR, -6, GETDATE()), 0);
END;

;WITH SrcPart AS (
    SELECT @ConvA1  AS CId, 'NVA001'  AS Emp, 'Owner'  AS Role
    UNION ALL SELECT @ConvA1,  'NVA002',  'Member'
    UNION ALL SELECT @ConvA1,  'NVA003',  'Member'
    UNION ALL SELECT @ConvA2,  'NVA001',  'Owner'
    UNION ALL SELECT @ConvA2,  'NVA002',  'Member'
    UNION ALL SELECT @ConvAB1, 'NVAB001', 'Owner'
    UNION ALL SELECT @ConvAB1, 'NVAB002', 'Member'
    UNION ALL SELECT @ConvAB1, 'NVAB003', 'Member'
    UNION ALL SELECT @ConvAC1, 'NVAC001', 'Owner'
    UNION ALL SELECT @ConvAC1, 'NVAC002', 'Member'
    UNION ALL SELECT @ConvAC1, 'NVAC003', 'Member'
)
INSERT INTO [dbo].[ChatParticipant] ([ConversationId], [IdEmployee], [MemberRole])
SELECT s.CId, s.Emp, s.Role
FROM SrcPart s
WHERE EXISTS (SELECT 1 FROM [dbo].[ChatConversation] c WHERE c.[ConversationId] = s.CId)
  AND EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] e WHERE e.[Id] = s.Emp)
  AND NOT EXISTS (SELECT 1 FROM [dbo].[ChatParticipant] p WHERE p.[ConversationId] = s.CId AND p.[IdEmployee] = s.Emp);

;WITH SrcMsg AS (
    SELECT @ConvA1  AS CId, 'NVA001'  AS Sender, N'Chào cả nhóm, mọi người kiểm tra lại bảng công và đơn tăng ca tháng 12 trước 16h hôm nay nhé.' AS Body, -12 AS Hrs
    UNION ALL SELECT @ConvA1,  'NVA002',  N'Dạ em đã chốt xong BHXH, BHYT, BHTN và thuế TNCN 7 bậc cho khối văn phòng Công ty A ạ.', -11
    UNION ALL SELECT @ConvA1,  'NVA003',  N'Bộ phận Kiểm toán đã rà soát xong các khoản phụ cấp miễn thuế, số liệu khớp hoàn toàn.', -9
    UNION ALL SELECT @ConvA2,  'NVA001',  N'Em tổng hợp giúp chị điểm KPI tháng 12 của các nhóm để kịp tính thưởng cuối kỳ nhé.', -8
    UNION ALL SELECT @ConvA2,  'NVA002',  N'Dạ em đang chạy tổng hợp KPI từ Bảng theo dõi công việc, khoảng 15 phút nữa em gửi chị xem ạ.', -7 -- Sửa: Dịch nội dung mẫu sang tiếng Việt.
    UNION ALL SELECT @ConvAB1, 'NVAB001', N'Nhóm AB hoàn tất kiểm thử các nhiệm vụ trạng thái Testing trong sáng nay để chốt Sprint Q4.', -6
    UNION ALL SELECT @ConvAB1, 'NVAB002', N'Em đã chuyển 2 nhiệm vụ sang Completed và cập nhật biên bản kiểm thử rồi anh ạ.', -5
    UNION ALL SELECT @ConvAC1, 'NVAC001', N'Mọi người xác nhận lịch phân ca gãy dịp Tết Dương lịch 2027 trên hệ thống nhé.', -4
    UNION ALL SELECT @ConvAC1, 'NVAC002', N'Em đã nhận lịch ca sáng/chiều ngày 31/12 và đăng ký đầy đủ rồi ạ.', -3
)
INSERT INTO [dbo].[ChatMessage] ([ConversationId], [SenderEmployeeId], [MessageType], [Content], [SentAt])
SELECT s.CId, s.Sender, 'Text', s.Body, DATEADD(HOUR, s.Hrs, SYSUTCDATETIME())
FROM SrcMsg s
WHERE EXISTS (SELECT 1 FROM [dbo].[ChatConversation] c WHERE c.[ConversationId] = s.CId)
  AND EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] e WHERE e.[Id] = s.Sender)
  AND NOT EXISTS (SELECT 1 FROM [dbo].[ChatMessage] m WHERE m.[ConversationId] = s.CId AND m.[SenderEmployeeId] = s.Sender AND m.[Content] = s.Body);
GO

-- 2.23. Danh mục API Endpoint và Ánh xạ Menu - API trong [UserManagement] (phục vụ màn hình 06.1 Phân quyền)
-- Thêm mới: Bổ sung danh mục Endpoint chuẩn HRM và ánh xạ Menu - API dạng idempotent để màn hình 06.1 có dữ liệu thật.
USE [UserManagement];
GO

;WITH SrcEp AS (
    SELECT 'EP_HRM_TASKS_GET'     AS Id, 'MOD_HRM' AS ModId, 'GET'  AS Mth, '/api/hrm/tasks'                AS Route, N'Xem danh sách công việc'           AS Name, 'HRM.Task.View'        AS Perm -- Sửa: Dịch nội dung mẫu sang tiếng Việt.
    UNION ALL SELECT 'EP_HRM_TASKS_POST',   'MOD_HRM', 'POST', '/api/hrm/tasks',                N'Tạo công việc trên bảng theo dõi công việc',           'HRM.Task.Create' -- Sửa: Dịch nội dung mẫu sang tiếng Việt.
    UNION ALL SELECT 'EP_HRM_PAY_GET',      'MOD_HRM', 'GET',  '/api/hrm/payroll',              N'Xem bảng lương chuẩn VN',             'HRM.Payroll.View'
    UNION ALL SELECT 'EP_HRM_PAY_CALC',     'MOD_HRM', 'POST', '/api/hrm/payroll/calculate',    N'Tính bảng lương chuẩn VN',            'HRM.Payroll.Calculate'
    UNION ALL SELECT 'EP_HRM_KPI_GET',      'MOD_HRM', 'GET',  '/api/hrm/kpi',                  N'Xem đánh giá KPI theo kỳ',            'HRM.Kpi.View'
    UNION ALL SELECT 'EP_HRM_KPI_CALC',     'MOD_HRM', 'POST', '/api/hrm/kpi/calculate',        N'Tính điểm KPI từ công việc',          'HRM.Kpi.Calculate'
    UNION ALL SELECT 'EP_HRM_VIOL_GET',     'MOD_HRM', 'GET',  '/api/hrm/violations',           N'Xem biên bản vi phạm & kỷ luật',      'HRM.Violation.View'
    UNION ALL SELECT 'EP_HRM_VIOL_APP',     'MOD_HRM', 'POST', '/api/hrm/violations/{id}/approve', N'Duyệt biên bản vi phạm',           'HRM.Violation.Approve'
    UNION ALL SELECT 'EP_HRM_REW_GET',      'MOD_HRM', 'GET',  '/api/hrm/rewards',              N'Xem quyết định khen thưởng',          'HRM.Reward.View'
    UNION ALL SELECT 'EP_HRM_CONT_GET',     'MOD_HRM', 'GET',  '/api/hrm/contracts',            N'Xem hợp đồng lao động',               'HRM.Contract.View'
    UNION ALL SELECT 'EP_HRM_ASSET_GET',    'MOD_HRM', 'GET',  '/api/hrm/assets',               N'Xem tài sản & cấp phát',              'HRM.Asset.View'
    UNION ALL SELECT 'EP_HRM_TRAIN_GET',    'MOD_HRM', 'GET',  '/api/hrm/training/courses',     N'Xem khóa đào tạo & ghi danh',         'HRM.Training.View'
    UNION ALL SELECT 'EP_HRM_MENUS_GET',    'MOD_HRM', 'GET',  '/api/hrm/menus',                N'Xem danh mục phân quyền Menu - API',  'SYS_ROLE_SYNC'
    UNION ALL SELECT 'EP_HRM_CHAT_GET',     'MOD_HRM', 'GET',  '/api/hrm/chat/conversations',           N'Xem hội thoại nhắn tin nội bộ',       'HRM.Chat.Send'
    -- Thêm mới: Ánh xạ quyền cho endpoint tóm tắt hội thoại (số tin chưa đọc & tin nhắn cuối) dùng trên Mobile.
    UNION ALL SELECT 'EP_HRM_CHAT_SUMMARY', 'MOD_HRM', 'GET',  '/api/hrm/chat/conversations/summaries', N'Xem tóm tắt hội thoại và tin chưa đọc', 'HRM.Chat.Send'
)
INSERT INTO [dbo].[AppApiEndpoint] ([Id], [ModuleId], [HttpMethod], [RouteTemplate], [DisplayName], [RequiredPermissionCode], [IsActive], [UpdateBy])
SELECT s.Id, s.ModId, s.Mth, s.Route, s.Name, s.Perm, 1, 'admin'
FROM SrcEp s
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[AppApiEndpoint] e WHERE e.[Id] = s.Id OR (e.[HttpMethod] = s.Mth AND e.[RouteTemplate] = s.Route));

;WITH SrcMap AS (
    SELECT 'MENU_HRM_PAY'  AS MId, 'EP_HRM_TASKS_GET'  AS EId, 'Read'    AS Act
    UNION ALL SELECT 'MENU_HRM_PAY',  'EP_HRM_TASKS_POST', 'Create'
    UNION ALL SELECT 'MENU_HRM_PAY',  'EP_HRM_PAY_GET',    'Read'
    UNION ALL SELECT 'MENU_HRM_PAY',  'EP_HRM_PAY_CALC',   'Approve'
    UNION ALL SELECT 'MENU_HRM_PAY',  'EP_HRM_KPI_GET',    'Read'
    UNION ALL SELECT 'MENU_HRM_PAY',  'EP_HRM_KPI_CALC',   'Approve'
    UNION ALL SELECT 'MENU_HRM_VIOL', 'EP_HRM_VIOL_GET',   'Read'
    UNION ALL SELECT 'MENU_HRM_VIOL', 'EP_HRM_VIOL_APP',   'Approve'
    UNION ALL SELECT 'MENU_HRM_VIOL', 'EP_HRM_REW_GET',    'Read'
    UNION ALL SELECT 'MENU_HRM_EMP',  'EP_HRM_CONT_GET',   'Read'
    UNION ALL SELECT 'MENU_HRM_EMP',  'EP_HRM_ASSET_GET',  'Read'
    UNION ALL SELECT 'MENU_HRM_EMP',  'EP_HRM_TRAIN_GET',  'Read'
    UNION ALL SELECT 'MENU_HRM_PERM', 'EP_HRM_MENUS_GET',  'Read'
    UNION ALL SELECT 'MENU_HRM_PERM', 'EP_HRM_CHAT_GET',   'Read'
)
INSERT INTO [dbo].[MenuApiMapping] ([MenuId], [EndpointId], [AccessAction])
SELECT s.MId, s.EId, s.Act
FROM SrcMap s
WHERE EXISTS (SELECT 1 FROM [dbo].[AppMenu] m WHERE m.[Id] = s.MId)
  AND EXISTS (SELECT 1 FROM [dbo].[AppApiEndpoint] e WHERE e.[Id] = s.EId)
  AND NOT EXISTS (SELECT 1 FROM [dbo].[MenuApiMapping] x WHERE x.[MenuId] = s.MId AND x.[EndpointId] = s.EId);
GO

-- Sửa: Dịch tên hiển thị của hai API công việc phía trên; cập nhật cả dữ liệu cũ nếu vẫn là tên mặc định, giữ nguyên tên người dùng tự đặt.
UPDATE [dbo].[AppApiEndpoint] SET [DisplayName] = N'Xem danh sách công việc' WHERE [Id] = 'EP_HRM_TASKS_GET' AND [DisplayName] COLLATE Latin1_General_100_BIN2 = N'Xem danh sách To-do Kanban';
UPDATE [dbo].[AppApiEndpoint] SET [DisplayName] = N'Tạo công việc trên bảng theo dõi công việc' WHERE [Id] = 'EP_HRM_TASKS_POST' AND [DisplayName] COLLATE Latin1_General_100_BIN2 = N'Tạo nhiệm vụ To-do Kanban';
GO

-- Thêm mới: Đổi tên menu công việc sang tiếng Việt. Chỉ cập nhật khi tên còn đúng giá trị mặc định cũ,
-- giữ nguyên tên do người quản trị tự đặt; chạy lại nhiều lần không thay đổi thêm. Không đổi mã menu hay đường dẫn.
-- Dữ liệu mặc định hiện tại sinh mục 04.1 từ phía ứng dụng; câu lệnh này áp dụng cho các menu công việc có lưu trong AppMenu.
USE [UserManagement];
UPDATE [dbo].[AppMenu]
SET [DisplayName] = CASE
        WHEN [DisplayName] COLLATE Latin1_General_100_BIN2 = N'04.1 To-do Kanban' OR [MenuCode] = 'HRM_TODO_KANBAN'
            THEN N'04.1 Bảng theo dõi công việc'
        ELSE N'Bảng theo dõi công việc'
    END
WHERE ([MenuCode] IN ('HRM_TODO_KANBAN', 'HRM_TASKS') OR [RoutePath] IN (N'/hrm/tasks', N'/tasks'))
  AND (
       ([DisplayName] COLLATE Latin1_General_100_BIN2 = N'04.1 To-do Kanban' AND DATALENGTH([DisplayName]) = DATALENGTH(N'04.1 To-do Kanban'))
    OR ([DisplayName] COLLATE Latin1_General_100_BIN2 = N'To-do Kanban' AND DATALENGTH([DisplayName]) = DATALENGTH(N'To-do Kanban'))
    OR ([DisplayName] COLLATE Latin1_General_100_BIN2 = N'To-do Task (3 bước)' AND DATALENGTH([DisplayName]) = DATALENGTH(N'To-do Task (3 bước)'))
    OR ([DisplayName] COLLATE Latin1_General_100_BIN2 = N'To-do Task' AND DATALENGTH([DisplayName]) = DATALENGTH(N'To-do Task'))
    OR ([DisplayName] COLLATE Latin1_General_100_BIN2 = N'To-do Kanban (3 bước)' AND DATALENGTH([DisplayName]) = DATALENGTH(N'To-do Kanban (3 bước)'))
  );
GO

-- Thêm mới: Cấp quyền Menu mẫu theo vai trò trong phạm vi CMP_A (idempotent) phục vụ màn hình 06.1 Phân quyền.
;WITH SrcGrant AS (
    SELECT 'ROL_SYS'     AS RId, 'MENU_HRM_ROOT' AS MId, 'CMP_A' AS Cmp, 1 AS V, 1 AS C, 1 AS U, 1 AS D, 1 AS A
    UNION ALL SELECT 'ROL_SYS',     'MENU_HRM_EMP',  'CMP_A', 1, 1, 1, 1, 1
    UNION ALL SELECT 'ROL_SYS',     'MENU_HRM_ATT',  'CMP_A', 1, 1, 1, 1, 1
    UNION ALL SELECT 'ROL_SYS',     'MENU_HRM_PAY',  'CMP_A', 1, 1, 1, 1, 1
    UNION ALL SELECT 'ROL_SYS',     'MENU_HRM_VIOL', 'CMP_A', 1, 1, 1, 1, 1
    UNION ALL SELECT 'ROL_SYS',     'MENU_HRM_PERM', 'CMP_A', 1, 1, 1, 1, 1
    UNION ALL SELECT 'ROL_HR',      'MENU_HRM_EMP',  'CMP_A', 1, 1, 1, 0, 1
    UNION ALL SELECT 'ROL_HR',      'MENU_HRM_VIOL', 'CMP_A', 1, 1, 1, 0, 1
    UNION ALL SELECT 'ROL_PAYROLL', 'MENU_HRM_PAY',  'CMP_A', 1, 1, 1, 0, 1
    UNION ALL SELECT 'ROL_AUDITOR', 'MENU_HRM_PAY',  'CMP_A', 1, 0, 0, 0, 0
)
INSERT INTO [dbo].[RoleMenuAccess] ([RoleId], [MenuId], [CompanyId], [CanView], [CanCreate], [CanUpdate], [CanDelete], [CanApprove], [UpdateBy])
SELECT s.RId, s.MId, s.Cmp, s.V, s.C, s.U, s.D, s.A, 'admin'
FROM SrcGrant s
WHERE EXISTS (SELECT 1 FROM [dbo].[Roles] r WHERE r.[RoleId] = s.RId)
  AND EXISTS (SELECT 1 FROM [dbo].[AppMenu] m WHERE m.[Id] = s.MId)
  AND NOT EXISTS (SELECT 1 FROM [dbo].[RoleMenuAccess] x WHERE x.[RoleId] = s.RId AND x.[MenuId] = s.MId AND ISNULL(x.[CompanyId], '') = s.Cmp);
GO


-- ============================================================================
-- 2.24. Dữ liệu mẫu Máy chấm công, Ánh xạ mã chấm công, Cấu hình Wi-Fi nội bộ (idempotent)
-- ============================================================================
USE [HRM];
GO

-- Thêm mới: Seed máy chấm công mẫu cho CMP_A và CMP_AB để kiểm thử liên kết thiết bị và đồng bộ dữ liệu.
IF NOT EXISTS (SELECT 1 FROM [dbo].[AttendanceDevice] WHERE [Id] = 'DEV_A_01')
BEGIN
    INSERT INTO [dbo].[AttendanceDevice] ([Id], [CompanyId], [DeviceCode], [DeviceName], [Protocol], [IpAddress], [Port], [SerialNumber], [Location], [CommKey], [SyncIntervalMinutes], [AutoSyncEnabled], [IsActive], [UpdateBy])
    VALUES ('DEV_A_01', 'CMP_A', 'ZK-A-01', N'Máy chấm công sảnh tầng 1 - Công ty A', 'ZKTeco', '127.0.0.1', 4370, 'ZK2026A0001', N'Sảnh chính tầng 1', 0, 30, 0, 1, 'admin');
END
IF NOT EXISTS (SELECT 1 FROM [dbo].[AttendanceDevice] WHERE [Id] = 'DEV_AB_01')
BEGIN
    INSERT INTO [dbo].[AttendanceDevice] ([Id], [CompanyId], [DeviceCode], [DeviceName], [Protocol], [IpAddress], [Port], [SerialNumber], [Location], [CommKey], [SyncIntervalMinutes], [AutoSyncEnabled], [IsActive], [UpdateBy])
    VALUES ('DEV_AB_01', 'CMP_AB', 'ZK-AB-01', N'Máy chấm công văn phòng Công ty AB', 'ZKTeco', '192.168.10.201', 4370, 'ZK2026AB001', N'Văn phòng chi nhánh AB', 0, 30, 0, 1, 'admin');
END
GO

-- Thêm mới: Seed ánh xạ mã chấm công trên máy -> nhân sự mẫu (chỉ chèn khi nhân sự và máy đều tồn tại).
IF EXISTS (SELECT 1 FROM [dbo].[AttendanceDevice] WHERE [Id] = 'DEV_A_01')
   AND EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] WHERE [Id] = 'NVA001')
   AND NOT EXISTS (SELECT 1 FROM [dbo].[AttendanceDeviceUserMap] WHERE [DeviceId] = 'DEV_A_01' AND [DeviceUserId] = '1001' AND [IsDeleted] = 0)
BEGIN
    INSERT INTO [dbo].[AttendanceDeviceUserMap] ([CompanyId], [DeviceId], [DeviceUserId], [IdEmployee], [Note], [UpdateBy])
    VALUES ('CMP_A', 'DEV_A_01', '1001', 'NVA001', N'Ánh xạ mẫu NVA001', 'admin');
END
IF EXISTS (SELECT 1 FROM [dbo].[AttendanceDevice] WHERE [Id] = 'DEV_A_01')
   AND EXISTS (SELECT 1 FROM [dbo].[EmployeeInformation] WHERE [Id] = 'NVA002')
   AND NOT EXISTS (SELECT 1 FROM [dbo].[AttendanceDeviceUserMap] WHERE [DeviceId] = 'DEV_A_01' AND [DeviceUserId] = '1002' AND [IsDeleted] = 0)
BEGIN
    INSERT INTO [dbo].[AttendanceDeviceUserMap] ([CompanyId], [DeviceId], [DeviceUserId], [IdEmployee], [Note], [UpdateBy])
    VALUES ('CMP_A', 'DEV_A_01', '1002', 'NVA002', N'Ánh xạ mẫu NVA002', 'admin');
END
GO

-- Thêm mới: Seed cấu hình Wi-Fi nội bộ / dải IP cho phép chấm công trên ứng dụng di động theo công ty.
IF NOT EXISTS (SELECT 1 FROM [dbo].[CompanyWifiRule] WHERE [Id] = 'WIFI_A_01')
BEGIN
    INSERT INTO [dbo].[CompanyWifiRule] ([Id], [CompanyId], [RuleName], [WifiSsid], [WifiBssid], [AllowedIpCidr], [Location], [IsActive], [UpdateBy])
    VALUES ('WIFI_A_01', 'CMP_A', N'Wi-Fi Văn phòng Công ty A', N'Contellation-Office', NULL, '192.168.1.0/24', N'Trụ sở chính Công ty A', 1, 'admin');
END
IF NOT EXISTS (SELECT 1 FROM [dbo].[CompanyWifiRule] WHERE [Id] = 'WIFI_A_LOCAL')
BEGIN
    INSERT INTO [dbo].[CompanyWifiRule] ([Id], [CompanyId], [RuleName], [WifiSsid], [WifiBssid], [AllowedIpCidr], [Location], [IsActive], [UpdateBy])
    VALUES ('WIFI_A_LOCAL', 'CMP_A', N'Mạng nội bộ kiểm thử Localhost', N'Contellation-Lab', NULL, '127.0.0.1/32', N'Môi trường kiểm thử cục bộ', 1, 'admin');
END
IF NOT EXISTS (SELECT 1 FROM [dbo].[CompanyWifiRule] WHERE [Id] = 'WIFI_AB_01')
BEGIN
    INSERT INTO [dbo].[CompanyWifiRule] ([Id], [CompanyId], [RuleName], [WifiSsid], [WifiBssid], [AllowedIpCidr], [Location], [IsActive], [UpdateBy])
    VALUES ('WIFI_AB_01', 'CMP_AB', N'Wi-Fi Văn phòng Công ty AB', N'Contellation-AB', NULL, '192.168.10.0/24', N'Chi nhánh Công ty AB', 1, 'admin');
END
GO

-- Thêm mới: Bổ sung danh mục API Endpoint mới cho Máy chấm công, Wi-Fi nội bộ, Chấm công Kiosk/QR/Wi-Fi vào [UserManagement].
USE [UserManagement];
GO

;WITH SrcEpNew AS (
    SELECT 'EP_HRM_DEV_GET'      AS Id, 'MOD_HRM' AS ModId, 'GET'  AS Mth, '/api/hrm/attendance-devices'                  AS Route, N'Xem danh sách máy chấm công'               AS Name, 'HRM.Attendance.View'  AS Perm
    UNION ALL SELECT 'EP_HRM_DEV_WRITE',   'MOD_HRM', 'POST', '/api/hrm/attendance-devices',                  N'Thêm/cấu hình máy chấm công',               'HRM.Attendance.Write'
    UNION ALL SELECT 'EP_HRM_DEV_SYNC',    'MOD_HRM', 'POST', '/api/hrm/attendance-devices/{id}/sync',        N'Đồng bộ dữ liệu từ máy chấm công',          'HRM.Attendance.Write'
    UNION ALL SELECT 'EP_HRM_DEV_IMPORT',  'MOD_HRM', 'POST', '/api/hrm/attendance-devices/import-file',      N'Nhập nhật ký chấm công từ file CSV/TXT',    'HRM.Attendance.Write'
    UNION ALL SELECT 'EP_HRM_WIFI_GET',    'MOD_HRM', 'GET',  '/api/hrm/attendance-wifi-rules',               N'Xem cấu hình Wi-Fi nội bộ chấm công',       'HRM.Attendance.View'
    UNION ALL SELECT 'EP_HRM_WIFI_WRITE',  'MOD_HRM', 'POST', '/api/hrm/attendance-wifi-rules',               N'Cấu hình Wi-Fi nội bộ chấm công',           'HRM.Attendance.Write'
    UNION ALL SELECT 'EP_HRM_QR_CHECKIN',  'MOD_HRM', 'POST', '/api/hrm/attendance-qr/issue',                 N'Phát mã QR chấm công xoay vòng',            'HRM.Attendance.View'
    UNION ALL SELECT 'EP_HRM_MOB_CHECKIN', 'MOD_HRM', 'POST', '/api/hrm/mobile-attendance/checkin',           N'Chấm công bằng QR / Wi-Fi / Kiosk',         'HRM.Attendance.View'
)
INSERT INTO [dbo].[AppApiEndpoint] ([Id], [ModuleId], [HttpMethod], [RouteTemplate], [DisplayName], [RequiredPermissionCode], [IsActive], [UpdateBy])
SELECT s.Id, s.ModId, s.Mth, s.Route, s.Name, s.Perm, 1, 'admin'
FROM SrcEpNew s
WHERE NOT EXISTS (SELECT 1 FROM [dbo].[AppApiEndpoint] e WHERE e.[Id] = s.Id OR (e.[HttpMethod] = s.Mth AND e.[RouteTemplate] = s.Route));

;WITH SrcMapNew AS (
    SELECT 'MENU_HRM_ATT' AS MId, 'EP_HRM_DEV_GET'      AS EId, 'Read'   AS Act
    UNION ALL SELECT 'MENU_HRM_ATT', 'EP_HRM_DEV_WRITE',   'Create'
    UNION ALL SELECT 'MENU_HRM_ATT', 'EP_HRM_DEV_SYNC',    'Update'
    UNION ALL SELECT 'MENU_HRM_ATT', 'EP_HRM_DEV_IMPORT',  'Create'
    UNION ALL SELECT 'MENU_HRM_ATT', 'EP_HRM_WIFI_GET',    'Read'
    UNION ALL SELECT 'MENU_HRM_ATT', 'EP_HRM_WIFI_WRITE',  'Create'
    UNION ALL SELECT 'MENU_HRM_ATT', 'EP_HRM_QR_CHECKIN',  'Read'
    UNION ALL SELECT 'MENU_HRM_ATT', 'EP_HRM_MOB_CHECKIN', 'Create'
)
INSERT INTO [dbo].[MenuApiMapping] ([MenuId], [EndpointId], [AccessAction])
SELECT s.MId, s.EId, s.Act
FROM SrcMapNew s
WHERE EXISTS (SELECT 1 FROM [dbo].[AppMenu] m WHERE m.[Id] = s.MId)
  AND EXISTS (SELECT 1 FROM [dbo].[AppApiEndpoint] e WHERE e.[Id] = s.EId)
  AND NOT EXISTS (SELECT 1 FROM [dbo].[MenuApiMapping] x WHERE x.[MenuId] = s.MId AND x.[EndpointId] = s.EId);
GO

PRINT N'Hoàn tất nạp dữ liệu kiểm thử Contellation HRM & UserManagement (TestData.sql).';
GO
