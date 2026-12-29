-- ============================================================================
-- CƠ SỞ DỮ LIỆU: [HRM] (Bản mở rộng từ HRM.sql gốc của dự án Contellation)
-- MỤC ĐÍCH: Quản lý Nhân sự (HRM) đầy đủ 5 phân hệ:
--   1. Quản lý người dùng / Nhân sự (thông tin, liên hệ, địa chỉ, bằng cấp -
--      chứng chỉ, quyền lợi - bảo hiểm, kinh nghiệm làm việc, chức vụ - chức
--      danh, phòng ban đa cấp)
--   2. Quản lý Ca làm việc & Chấm công (loại ca, ca làm việc, phân ca, chấm
--      công theo ca, ngày lễ, nghỉ phép, tăng ca)
--   3. To-do Task theo cấp bậc / phòng ban (3 bước: Nhiệm vụ được giao ->
--      Kiểm thử -> Hoàn thành; đánh giá thang điểm 10 tương đương 5 sao)
--   4. Tính lương theo tiêu chuẩn Việt Nam (BHXH/BHYT/BHTN có trần, 7 bậc
--      thuế TNCN lũy tiến, OT 150%/200%/300%, ca đêm +30%) & KPI tạm tính
--      theo To-do Task
--   5. Nhắn tin nội bộ trong nền tảng (đặt ở phần cuối theo đúng yêu cầu)
-- TƯƠNG THÍCH: SQL Server 2019+ (15.0) - Thuần T-SQL, 0 thư viện ngoài.
-- GHI CHÚ: Giữ nguyên toàn bộ 19 bảng gốc để tương thích ngược; mọi chỉnh sửa
--          kiểu dữ liệu/khóa ngoại và bảng thêm mới đều có chú thích tiếng Việt
--          giải thích lý do.
-- CẬP NHẬT (theo góp ý): thêm ca Part-time/Ca gãy qua [WorkShiftSegment]; chuẩn hóa
--          địa chỉ bằng [VnProvince] -> [VnDistrict] -> [VnWard]; tinh gọn bảng và bổ sung 8 View tổng hợp.
-- ============================================================================

-- Thêm mới: Tự tạo Database [HRM] nếu chưa có để script chạy lại nhiều lần không lỗi.
IF DB_ID(N'HRM') IS NULL
BEGIN
    CREATE DATABASE [HRM];
END
GO

USE [HRM]
GO

SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO

-- ============================================================================
-- PHẦN 0: ĐỒNG BỘ CÁC VAI TRÒ GỐC SQL SERVER TRONG [HRM]
-- Lý do thêm mới: Khớp tên vai trò với [UserManagement] để cấp quyền trực tiếp
-- trên bảng/thủ tục của [HRM] theo mô hình phân quyền SQL Server.
-- ============================================================================

IF DATABASE_PRINCIPAL_ID(N'db_hrm_sysadmin') IS NULL        CREATE ROLE [db_hrm_sysadmin];
IF DATABASE_PRINCIPAL_ID(N'db_hrm_hr_manager') IS NULL      CREATE ROLE [db_hrm_hr_manager];
IF DATABASE_PRINCIPAL_ID(N'db_hrm_payroll_officer') IS NULL CREATE ROLE [db_hrm_payroll_officer];
IF DATABASE_PRINCIPAL_ID(N'db_hrm_dept_manager') IS NULL    CREATE ROLE [db_hrm_dept_manager];
IF DATABASE_PRINCIPAL_ID(N'db_hrm_team_lead') IS NULL       CREATE ROLE [db_hrm_team_lead];
IF DATABASE_PRINCIPAL_ID(N'db_hrm_employee') IS NULL        CREATE ROLE [db_hrm_employee];
IF DATABASE_PRINCIPAL_ID(N'db_hrm_auditor') IS NULL         CREATE ROLE [db_hrm_auditor];
GO

-- ============================================================================
-- PHẦN 0B: NÂNG CẤP NẾU ĐÃ CHẠY BẢN HRM.sql TRƯỚC (commit ff23a7a)
-- Lý do thêm mới: các bảng được tạo bằng IF OBJECT_ID IS NULL nên nếu DB đã có bảng cũ,
-- thay đổi cấu trúc sẽ không được áp dụng. Khối này chỉ chạy khi phát hiện cấu trúc cũ.
-- ============================================================================

-- Nâng cấp [WorkShift]: bỏ [BreakStartTime]/[BreakEndTime] vì khung giờ đã chuyển sang [WorkShiftSegment].
IF COL_LENGTH(N'dbo.WorkShift', N'BreakStartTime') IS NOT NULL
    ALTER TABLE [dbo].[WorkShift] DROP COLUMN [BreakStartTime];
GO
IF COL_LENGTH(N'dbo.WorkShift', N'BreakEndTime') IS NOT NULL
    ALTER TABLE [dbo].[WorkShift] DROP COLUMN [BreakEndTime];
GO

-- Nâng cấp [ChatConversation]: bỏ [LastMessageAt] vì lấy qua [vw_ChatMessageDetail].
IF COL_LENGTH(N'dbo.ChatConversation', N'LastMessageAt') IS NOT NULL
    ALTER TABLE [dbo].[ChatConversation] DROP COLUMN [LastMessageAt];
GO

-- Nâng cấp [EmployeeAddress] cũ (có cột nhập tay [Province]): chỉ tự chuyển đổi khi bảng CHƯA có dữ liệu,
-- để không làm mất địa chỉ đã nhập; nếu đã có dữ liệu thì dừng và báo cần chuyển đổi thủ công.
IF OBJECT_ID(N'[dbo].[EmployeeAddress]', N'U') IS NOT NULL
   AND COL_LENGTH(N'dbo.EmployeeAddress', N'Province') IS NOT NULL
BEGIN
    IF EXISTS (SELECT 1 FROM [dbo].[EmployeeAddress])
    BEGIN
        RAISERROR(N'[EmployeeAddress] bản cũ đang có dữ liệu nhập tay Tỉnh/Quận/Phường. Hãy sao lưu và chuyển đổi sang [WardId] thủ công trước khi chạy tiếp.', 16, 1);
        SET NOEXEC ON;
    END
    ELSE
    BEGIN
        DROP TABLE [dbo].[EmployeeAddress]; -- Tạo lại ở phần 1 với cấu trúc mới dùng [WardId]
    END
END
GO

-- ============================================================================
-- PHẦN 1: QUẢN LÝ NGƯỜI DÙNG / NHÂN SỰ (EMPLOYEE MANAGEMENT)
-- ============================================================================

-- Chỉnh sửa từ bảng gốc [Department]:
--   - Sửa [DisplayName] từ nchar(10) lên nvarchar(150) vì nchar(10) quá ngắn, bị cắt cụt tên phòng ban tiếng Việt.
--   - Thêm [DepartmentCode], [ParentDepartmentId], [HierarchyLevel], [ManagerEmployeeId], [Description], [UpdateTime]
--     để hỗ trợ cây phòng ban nhiều cấp phục vụ giao To-do Task và phân quyền theo phòng ban.
IF OBJECT_ID(N'[dbo].[Department]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Department] (
        [Id]                 VARCHAR(10)   NOT NULL,
        [DepartmentCode]     VARCHAR(20)   NULL,
        [DisplayName]        NVARCHAR(150) NOT NULL,
        [ParentDepartmentId] VARCHAR(10)   NULL, -- FK tự tham chiếu tạo cây phòng ban nhiều cấp
        [HierarchyLevel]     TINYINT       NOT NULL CONSTRAINT [DF_Department_Level] DEFAULT (1),
        [ManagerEmployeeId]  VARCHAR(12)   NULL, -- Trưởng phòng ban (gắn FK sau khi tạo EmployeeInformation)
        [Description]        NVARCHAR(500) NULL,
        [CreateTime]         DATETIME      NULL CONSTRAINT [DF_Department_CreateTime] DEFAULT (GETDATE()),
        [UpdateTime]         DATETIME      NULL,
        [UpdateBy]           VARCHAR(12)   NULL,
        [IsDeleted]          BIT           NULL CONSTRAINT [DF_Department_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_Department_1] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_Department_Parent] FOREIGN KEY ([ParentDepartmentId]) REFERENCES [dbo].[Department] ([Id])
    );
END
GO

-- Chỉnh sửa từ bảng gốc [CompanyPosition]:
--   - Mở rộng [DisplayName] lên nvarchar(100) và bổ sung [JobTitle] (chức danh), [HierarchyLevel] (cấp bậc 1..10),
--     [ParentPositionId], [Description], [UpdateTime], [IsDeleted] để quản lý rõ chức vụ - chức danh và thứ bậc giao việc.
IF OBJECT_ID(N'[dbo].[CompanyPosition]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[CompanyPosition] (
        [Id]               VARCHAR(10)   NOT NULL,
        [DisplayName]      NVARCHAR(100) NOT NULL, -- Tên chức vụ (vd: Giám đốc, Trưởng phòng, Chuyên viên)
        [JobTitle]         NVARCHAR(100) NULL,     -- Chức danh chuyên môn (vd: Senior .NET Developer, HRBP)
        [HierarchyLevel]   TINYINT       NOT NULL CONSTRAINT [DF_CompanyPosition_Level] DEFAULT (5), -- 1 = Cao nhất
        [ParentPositionId] VARCHAR(10)   NULL,
        [Description]      NVARCHAR(500) NULL,
        [CreateTime]       DATETIME      NULL CONSTRAINT [DF_CompanyPosition_CreateTime] DEFAULT (GETDATE()),
        [UpdateTime]       DATETIME      NULL,
        [UpdateBy]         VARCHAR(12)   NULL,
        [IsDeleted]        BIT           NULL CONSTRAINT [DF_CompanyPosition_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_CompanyPosition_1] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_CompanyPosition_Parent] FOREIGN KEY ([ParentPositionId]) REFERENCES [dbo].[CompanyPosition] ([Id])
    );
END
GO

-- Chỉnh sửa từ bảng gốc [LevelSalary]:
--   - Bảng gốc chỉ có [Id], [CreateTime], [UpdateBy]; thêm [DisplayName], [BaseSalary], [InsuranceSalary],
--     [AllowanceDefault], [EffectiveFrom], [EffectiveTo], [IsDeleted] để tra cứu bậc lương có hiệu lực theo ngày.
IF OBJECT_ID(N'[dbo].[LevelSalary]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[LevelSalary] (
        [Id]               VARCHAR(10)    NOT NULL,
        [DisplayName]      NVARCHAR(100)  NULL,
        [BaseSalary]       DECIMAL(18, 2) NOT NULL CONSTRAINT [DF_LevelSalary_Base] DEFAULT (0),
        [InsuranceSalary]  DECIMAL(18, 2) NOT NULL CONSTRAINT [DF_LevelSalary_Ins] DEFAULT (0),
        [AllowanceDefault] DECIMAL(18, 2) NOT NULL CONSTRAINT [DF_LevelSalary_Allow] DEFAULT (0),
        [EffectiveFrom]    DATE           NULL,
        [EffectiveTo]      DATE           NULL,
        [CreateTime]       DATETIME       NULL CONSTRAINT [DF_LevelSalary_CreateTime] DEFAULT (GETDATE()),
        [UpdateBy]         VARCHAR(12)    NULL,
        [IsDeleted]        BIT            NULL CONSTRAINT [DF_LevelSalary_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_LevelSalary] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

-- Chỉnh sửa từ bảng gốc [EmployeeInformation]:
--   - Giữ nguyên toàn bộ cột gốc ([Id], [DisplayName], [Birthday], [Gender], [IdDepartment], [Address], [IdLevelSalary], [UpdateBy], [CreateTime]).
--   - Thêm [UserId] liên kết 1-1 với [UserManagement].[dbo].[Users], bổ sung CCCD/CMND, MST TNCN, số sổ BHXH,
--     số người phụ thuộc (phục vụ giảm trừ gia cảnh thuế TNCN VN), tài khoản ngân hàng, quản lý trực tiếp và trạng thái làm việc.
IF OBJECT_ID(N'[dbo].[EmployeeInformation]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeInformation] (
        [Id]                  VARCHAR(12)      NOT NULL,
        [UserId]              UNIQUEIDENTIFIER NULL, -- Liên kết 1-1 tới [UserManagement].[dbo].[Users].[UserId]
        [DisplayName]         NVARCHAR(100)    NOT NULL, -- Mở rộng từ 50 lên 100 cho họ tên tiếng Việt đầy đủ
        [FirstName]           NVARCHAR(50)     NULL,
        [LastName]            NVARCHAR(50)     NULL,
        [Birthday]            DATE             NULL,
        [Gender]              BIT              NULL, -- 1 = Nam, 0 = Nữ
        [MaritalStatus]       NVARCHAR(30)     NULL, -- Độc thân, Đã kết hôn, ...
        [Nationality]         NVARCHAR(60)     NULL CONSTRAINT [DF_EmpInfo_Nationality] DEFAULT (N'Việt Nam'),
        [CitizenId]           VARCHAR(20)      NULL, -- Số CCCD / CMND
        [CitizenIdIssueDate]  DATE             NULL,
        [CitizenIdIssuePlace] NVARCHAR(150)    NULL,
        [TaxCode]             VARCHAR(20)      NULL, -- Mã số thuế TNCN cá nhân
        [SocialInsuranceNo]   VARCHAR(20)      NULL, -- Mã số sổ BHXH
        [DependentCount]      INT              NOT NULL CONSTRAINT [DF_EmpInfo_DependentCount] DEFAULT (0), -- Số người phụ thuộc giảm trừ gia cảnh
        [BankName]            NVARCHAR(100)    NULL,
        [BankAccountNo]       VARCHAR(30)      NULL,
        [BankBranch]          NVARCHAR(100)    NULL,
        [AvatarUrl]           NVARCHAR(300)    NULL,
        [IdDepartment]        VARCHAR(10)      NULL,
        [IdPosition]          VARCHAR(10)      NULL, -- Chức vụ hiện tại chính
        [DirectManagerId]     VARCHAR(12)      NULL, -- Quản lý trực tiếp (cây phân cấp quản lý)
        [Address]             NVARCHAR(220)    NULL, -- Giữ lại cột gốc làm địa chỉ hiển thị nhanh
        [IdLevelSalary]       VARCHAR(10)      NULL,
        [HireDate]            DATE             NULL,
        [ProbationEndDate]    DATE             NULL,
        [ResignDate]          DATE             NULL,
        [EmploymentStatus]    VARCHAR(20)      NOT NULL CONSTRAINT [DF_EmpInfo_Status] DEFAULT ('Active'), -- Probation, Active, OnLeave, Resigned
        [UpdateBy]            VARCHAR(12)      NULL,
        [CreateTime]          DATETIME         NULL CONSTRAINT [DF_EmpInfo_CreateTime] DEFAULT (GETDATE()),
        [UpdateTime]          DATETIME         NULL,
        [IsDeleted]           BIT              NOT NULL CONSTRAINT [DF_EmpInfo_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_EmployeeInformation_1] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_EmployeeInformation_Department]  FOREIGN KEY ([IdDepartment])    REFERENCES [dbo].[Department] ([Id]),
        CONSTRAINT [FK_EmployeeInformation_Position]    FOREIGN KEY ([IdPosition])      REFERENCES [dbo].[CompanyPosition] ([Id]),
        CONSTRAINT [FK_EmployeeInformation_LevelSalary] FOREIGN KEY ([IdLevelSalary])   REFERENCES [dbo].[LevelSalary] ([Id]),
        CONSTRAINT [FK_EmployeeInformation_Manager]     FOREIGN KEY ([DirectManagerId]) REFERENCES [dbo].[EmployeeInformation] ([Id]),
        CONSTRAINT [CK_EmployeeInformation_Status]      CHECK ([EmploymentStatus] IN ('Probation', 'Active', 'OnLeave', 'Resigned')),
        CONSTRAINT [CK_EmployeeInformation_Dependents]  CHECK ([DependentCount] >= 0)
    );

    CREATE UNIQUE NONCLUSTERED INDEX [UX_EmployeeInformation_UserId]
        ON [dbo].[EmployeeInformation] ([UserId])
        WHERE [UserId] IS NOT NULL AND [IsDeleted] = 0;

    CREATE UNIQUE NONCLUSTERED INDEX [UX_EmployeeInformation_CitizenId]
        ON [dbo].[EmployeeInformation] ([CitizenId])
        WHERE [CitizenId] IS NOT NULL AND [IsDeleted] = 0;
END
GO

-- Thêm mới: Bổ sung khóa ngoại [Department].[ManagerEmployeeId] -> [EmployeeInformation].[Id] sau khi cả 2 bảng đã tạo.
IF NOT EXISTS (SELECT 1 FROM sys.foreign_keys WHERE [name] = N'FK_Department_ManagerEmployee')
BEGIN
    ALTER TABLE [dbo].[Department] WITH CHECK ADD CONSTRAINT [FK_Department_ManagerEmployee]
        FOREIGN KEY ([ManagerEmployeeId]) REFERENCES [dbo].[EmployeeInformation] ([Id]);
END
GO

-- Thêm mới: Bảng [EmployeeContact] quản lý thông tin liên hệ chi tiết (cá nhân, công việc và người liên hệ khẩn cấp).
IF OBJECT_ID(N'[dbo].[EmployeeContact]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeContact] (
        [ContactId]             INT           IDENTITY(1,1) NOT NULL,
        [IdEmployee]            VARCHAR(12)   NOT NULL,
        [PersonalPhone]         VARCHAR(20)   NULL,
        [WorkPhone]             VARCHAR(20)   NULL,
        [PersonalEmail]         NVARCHAR(150) NULL,
        [WorkEmail]             NVARCHAR(150) NULL,
        [ZaloOrChatHandle]      NVARCHAR(100) NULL,
        [EmergencyContactName]  NVARCHAR(100) NULL,
        [EmergencyRelationship] NVARCHAR(50)  NULL,
        [EmergencyPhone]        VARCHAR(20)   NULL,
        [IsPrimary]             BIT           NOT NULL CONSTRAINT [DF_EmpContact_IsPrimary] DEFAULT (1),
        [CreateTime]            DATETIME      NOT NULL CONSTRAINT [DF_EmpContact_CreateTime] DEFAULT (GETDATE()),
        [UpdateTime]            DATETIME      NULL,
        [UpdateBy]              VARCHAR(12)   NULL,
        [IsDeleted]             BIT           NOT NULL CONSTRAINT [DF_EmpContact_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_EmployeeContact] PRIMARY KEY CLUSTERED ([ContactId] ASC),
        CONSTRAINT [FK_EmployeeContact_Employee] FOREIGN KEY ([IdEmployee]) REFERENCES [dbo].[EmployeeInformation] ([Id])
    );
END
GO

-- Thêm mới (tinh gọn theo góp ý của người dùng): 3 bảng danh mục hành chính Việt Nam [VnProvince] -> [VnDistrict] -> [VnWard]
-- nối với nhau bằng PK/FK, thay cho việc nhập tay tên Tỉnh/Quận/Phường dạng chuỗi ở [EmployeeAddress].
IF OBJECT_ID(N'[dbo].[VnProvince]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[VnProvince] (
        [Id]                 INT           IDENTITY(1,1) NOT NULL,
        [Code]               VARCHAR(3)    NOT NULL, -- Mã tỉnh/thành chính thức (01..96)
        [Name]               NVARCHAR(100) NOT NULL,
        [AdministrativeType] NVARCHAR(30)  NOT NULL, -- Thành phố Trung ương / Tỉnh
        CONSTRAINT [PK_VnProvince] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [UQ_VnProvince_Code] UNIQUE ([Code]),
        CONSTRAINT [CK_VnProvince_Type] CHECK ([AdministrativeType] IN (N'Thành phố Trung ương', N'Tỉnh'))
    );
END
GO

IF OBJECT_ID(N'[dbo].[VnDistrict]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[VnDistrict] (
        [Id]         INT           IDENTITY(1,1) NOT NULL,
        [ProvinceId] INT           NOT NULL, -- FK -> [VnProvince].[Id]
        [Code]       VARCHAR(5)    NOT NULL, -- Mã quận/huyện chính thức
        [Name]       NVARCHAR(100) NOT NULL,
        CONSTRAINT [PK_VnDistrict] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [UQ_VnDistrict_Code] UNIQUE ([Code]),
        CONSTRAINT [FK_VnDistrict_Province] FOREIGN KEY ([ProvinceId]) REFERENCES [dbo].[VnProvince] ([Id])
    );
    CREATE NONCLUSTERED INDEX [IX_VnDistrict_ProvinceId] ON [dbo].[VnDistrict] ([ProvinceId]);
END
GO

IF OBJECT_ID(N'[dbo].[VnWard]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[VnWard] (
        [Id]         INT           IDENTITY(1,1) NOT NULL,
        [DistrictId] INT           NOT NULL, -- FK -> [VnDistrict].[Id]
        [Code]       VARCHAR(6)    NOT NULL, -- Mã phường/xã chính thức
        [Name]       NVARCHAR(100) NOT NULL,
        CONSTRAINT [PK_VnWard] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [UQ_VnWard_Code] UNIQUE ([Code]),
        CONSTRAINT [FK_VnWard_District] FOREIGN KEY ([DistrictId]) REFERENCES [dbo].[VnDistrict] ([Id])
    );
    CREATE NONCLUSTERED INDEX [IX_VnWard_DistrictId] ON [dbo].[VnWard] ([DistrictId]);
END
GO

-- Chỉnh sửa bảng [EmployeeAddress] (thêm ở bản trước, chưa có dữ liệu thật):
--   - Bỏ 3 cột nhập tay [Province], [District], [Ward] vì trùng lặp, dễ sai chính tả; thay bằng duy nhất [WardId]
--     (FK -> [VnWard]) để suy ra Quận/Huyện và Tỉnh/Thành qua [vw_EmployeeAddressDetail] theo đúng góp ý của người dùng.
--   - Bỏ [UpdateTime], [UpdateBy], [IsDeleted] để bảng gọn, chỉ giữ khóa chính, khóa ngoại và dữ liệu cốt lõi.
--   - Giữ tên khóa [AddressId] và [IdEmployee] theo quy ước đặt tên sẵn có của HRM (thay cho Id/EmployeeId) để đồng bộ với các bảng khác.
IF OBJECT_ID(N'[dbo].[EmployeeAddress]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeAddress] (
        [AddressId]     INT           IDENTITY(1,1) NOT NULL,
        [IdEmployee]    VARCHAR(12)   NOT NULL, -- FK -> [EmployeeInformation].[Id]
        [AddressType]   VARCHAR(20)   NOT NULL, -- Permanent (Thường trú), Temporary (Tạm trú), Hometown (Quê quán)
        [WardId]        INT           NOT NULL, -- FK -> [VnWard].[Id]; Quận/Huyện & Tỉnh/Thành lấy qua View
        [StreetAddress] NVARCHAR(250) NOT NULL, -- Số nhà, tên đường
        [IsPrimary]     BIT           NOT NULL CONSTRAINT [DF_EmpAddress_IsPrimary] DEFAULT (0),
        [CreateTime]    DATETIME      NOT NULL CONSTRAINT [DF_EmpAddress_CreateTime] DEFAULT (GETDATE()),
        CONSTRAINT [PK_EmployeeAddress] PRIMARY KEY CLUSTERED ([AddressId] ASC),
        CONSTRAINT [FK_EmployeeAddress_Employee] FOREIGN KEY ([IdEmployee]) REFERENCES [dbo].[EmployeeInformation] ([Id]),
        CONSTRAINT [FK_EmployeeAddress_Ward]     FOREIGN KEY ([WardId])     REFERENCES [dbo].[VnWard] ([Id]),
        CONSTRAINT [CK_EmployeeAddress_Type] CHECK ([AddressType] IN ('Permanent', 'Temporary', 'Hometown'))
    );
    CREATE NONCLUSTERED INDEX [IX_EmployeeAddress_Employee] ON [dbo].[EmployeeAddress] ([IdEmployee], [AddressType]);
END
GO

-- Chỉnh sửa từ bảng gốc [Education]:
--   - Bổ sung khóa ngoại [FK_Education_EmployeeInformation] (bản gốc bị thiếu) và các cột trình độ/xếp loại/tệp bằng cấp.
IF OBJECT_ID(N'[dbo].[Education]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Education] (
        [IsOnly]         INT           NOT NULL,
        [IdEmployee]     VARCHAR(12)   NOT NULL,
        [CollegenName]   NVARCHAR(150) NULL, -- Mở rộng từ 50 lên 150 cho tên trường ĐH/CĐ đầy đủ
        [Major]          NVARCHAR(100) NULL,
        [DegreeLevel]    NVARCHAR(50)  NULL, -- Thêm mới: Trung cấp, Cao đẳng, Đại học, Thạc sĩ, Tiến sĩ
        [Grade]          NVARCHAR(50)  NULL, -- Thêm mới: Xuất sắc, Giỏi, Khá, Trung bình
        [GraduationYear] SMALLINT      NULL, -- Thêm mới: Năm tốt nghiệp
        [AttachmentUrl]  NVARCHAR(300) NULL, -- Thêm mới: Bản scan bằng cấp
        [StartDate]      DATE          NULL,
        [EndDate]        DATE          NULL,
        [OrderIndex]     INT           NULL,
        [IsDeleted]      BIT           NULL CONSTRAINT [DF_Education_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_Education] PRIMARY KEY CLUSTERED ([IsOnly] ASC, [IdEmployee] ASC),
        CONSTRAINT [FK_Education_EmployeeInformation] FOREIGN KEY ([IdEmployee]) REFERENCES [dbo].[EmployeeInformation] ([Id])
    );
END
GO

-- Chỉnh sửa từ bảng gốc [Catificate]:
--   - Giữ nguyên tên bảng [Catificate] để không làm gãy code cũ đang truy vấn bảng này.
--   - Bổ sung khóa ngoại [FK_Catificate_EmployeeInformation] (bản gốc bị thiếu), mã chứng chỉ, điểm/xếp hạng và tệp đính kèm.
IF OBJECT_ID(N'[dbo].[Catificate]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Catificate] (
        [IdEmployee]      VARCHAR(12)   NOT NULL,
        [IsOnly]          INT           NOT NULL,
        [DisplayName]     NVARCHAR(150) NOT NULL, -- Mở rộng từ 50 lên 150
        [CertificateCode] VARCHAR(50)   NULL,     -- Thêm mới: Mã số chứng chỉ
        [Provider]        NVARCHAR(150) NULL,     -- Mở rộng từ 50 lên 150
        [ScoreOrRank]     NVARCHAR(50)  NULL,     -- Thêm mới: Điểm số / Hạng chứng chỉ (vd: IELTS 7.5, AWS SAA)
        [AttachmentUrl]   NVARCHAR(300) NULL,     -- Thêm mới: Bản scan chứng chỉ
        [StartDate]       DATE          NULL,
        [EndDate]         DATE          NULL,
        [OrderIndex]      INT           NULL,
        [IsDeleted]       BIT           NULL CONSTRAINT [DF_Catificate_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_Catificate] PRIMARY KEY CLUSTERED ([IdEmployee] ASC, [IsOnly] ASC),
        CONSTRAINT [FK_Catificate_EmployeeInformation] FOREIGN KEY ([IdEmployee]) REFERENCES [dbo].[EmployeeInformation] ([Id])
    );
END
GO

-- Chỉnh sửa từ bảng gốc [WorkHistory]:
--   - Bản gốc bị thiếu Primary Key và Foreign Key; thêm [PK_WorkHistory] và [FK_WorkHistory_EmployeeInformation].
--   - Giữ nguyên tên cột gốc [Postition], [CompaynyName] (mở rộng độ dài) để tương thích ngược, bổ sung mô tả công việc,
--     lý do nghỉ việc và thông tin người tham chiếu.
IF OBJECT_ID(N'[dbo].[WorkHistory]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[WorkHistory] (
        [IdEmployee]       VARCHAR(12)    NOT NULL,
        [IsOnly]           INT            NOT NULL,
        [Postition]        NVARCHAR(100)  NULL,
        [CompaynyName]     NVARCHAR(150)  NULL,
        [JobDescription]   NVARCHAR(1000) NULL, -- Thêm mới: Mô tả công việc đã đảm nhiệm
        [ReasonForLeaving] NVARCHAR(300)  NULL, -- Thêm mới: Lý do nghỉ việc
        [ReferenceName]    NVARCHAR(100)  NULL, -- Thêm mới: Người tham chiếu
        [ReferencePhone]   VARCHAR(20)    NULL, -- Thêm mới: SĐT người tham chiếu
        [StartDate]        DATE           NULL,
        [EndDate]          DATE           NULL,
        [OrderIndex]       INT            NULL,
        [IsDeleted]        BIT            NULL CONSTRAINT [DF_WorkHistory_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_WorkHistory] PRIMARY KEY CLUSTERED ([IdEmployee] ASC, [IsOnly] ASC),
        CONSTRAINT [FK_WorkHistory_EmployeeInformation] FOREIGN KEY ([IdEmployee]) REFERENCES [dbo].[EmployeeInformation] ([Id])
    );
END
GO

-- Chỉnh sửa từ bảng gốc [Insurance]:
--   - Sửa [DisplayName] từ nchar(10) lên nvarchar(150) để chứa đủ tên loại bảo hiểm tiếng Việt.
--   - Thêm [InsuranceType], [EmployeeRate], [EmployerRate] phục vụ cấu hình BHXH/BHYT/BHTN/Bảo hiểm sức khỏe.
IF OBJECT_ID(N'[dbo].[Insurance]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Insurance] (
        [Id]            VARCHAR(10)   NOT NULL,
        [DisplayName]   NVARCHAR(150) NOT NULL,
        [InsuranceType] VARCHAR(30)   NULL, -- Mandatory (Bắt buộc: BHXH/BHYT/BHTN), Supplemental (Tự nguyện/Sức khỏe)
        [EmployeeRate]  DECIMAL(5, 4) NULL, -- Tỷ lệ NLĐ đóng (vd: 0.0800 = 8%)
        [EmployerRate]  DECIMAL(5, 4) NULL, -- Tỷ lệ DN đóng (vd: 0.1750 = 17.5%)
        [CreateTime]    DATETIME      NULL CONSTRAINT [DF_Insurance_CreateTime] DEFAULT (GETDATE()),
        [UpdateBy]      VARCHAR(12)   NULL,
        [IsDeleted]     BIT           NULL CONSTRAINT [DF_Insurance_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_Insurance_1] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

-- Chỉnh sửa từ bảng gốc [EmployeeInsurance]:
--   - Thêm [PolicyNumber] (số thẻ BHYT / số hợp đồng BH), [HospitalRegistration] (nơi ĐK KCB ban đầu), [MonthlyPremium], [IsDeleted].
IF OBJECT_ID(N'[dbo].[EmployeeInsurance]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeInsurance] (
        [IsOnly]               INT            NOT NULL,
        [IdEmployee]           VARCHAR(12)    NOT NULL,
        [IdInsurance]          VARCHAR(10)    NOT NULL,
        [PolicyNumber]         VARCHAR(50)    NULL, -- Thêm mới: Số thẻ BHYT / số sổ BH
        [HospitalRegistration] NVARCHAR(200)  NULL, -- Thêm mới: Nơi đăng ký khám chữa bệnh ban đầu
        [MonthlyPremium]       DECIMAL(18, 2) NULL, -- Thêm mới: Phí bảo hiểm bổ sung hàng tháng (nếu có)
        [ReleaseDate]          DATE           NULL,
        [ExpirationDate]       DATE           NULL,
        [PlaceRelease]         NVARCHAR(150)  NULL,
        [IsDeleted]            BIT            NULL CONSTRAINT [DF_EmpInsurance_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_EmployeeInsurance] PRIMARY KEY CLUSTERED ([IsOnly] ASC, [IdEmployee] ASC, [IdInsurance] ASC),
        CONSTRAINT [FK_EmployeeInsurance_EmployeeInformation] FOREIGN KEY ([IdEmployee])  REFERENCES [dbo].[EmployeeInformation] ([Id]),
        CONSTRAINT [FK_EmployeeInsurance_Insurance]           FOREIGN KEY ([IdInsurance]) REFERENCES [dbo].[Insurance] ([Id])
    );
END
GO

-- Chỉnh sửa từ bảng gốc [CompanyPolicy] & [EmployeePolicy]:
--   - Mở rộng [DisplayName], bổ sung mô tả quyền lợi/chính sách và giá trị phúc lợi ([BenefitAmount]).
IF OBJECT_ID(N'[dbo].[CompanyPolicy]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[CompanyPolicy] (
        [Id]          VARCHAR(10)   NOT NULL,
        [DisplayName] NVARCHAR(150) NOT NULL,
        [PolicyType]  NVARCHAR(50)  NULL, -- Thêm mới: Phúc lợi, Công đoàn, Khám sức khỏe, Du lịch, Cổ phần
        [Description] NVARCHAR(500) NULL,
        [CreateTime]  DATETIME      NULL CONSTRAINT [DF_CompanyPolicy_CreateTime] DEFAULT (GETDATE()),
        [UpdateBy]    VARCHAR(12)   NULL,
        [IsDeleted]   BIT           NULL CONSTRAINT [DF_CompanyPolicy_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_CompanyPolicy] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

IF OBJECT_ID(N'[dbo].[EmployeePolicy]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeePolicy] (
        [IsOnly]         INT            NOT NULL,
        [IdEmployee]     VARCHAR(12)    NOT NULL,
        [IdPolicy]       VARCHAR(10)    NOT NULL,
        [BenefitAmount]  DECIMAL(18, 2) NULL, -- Thêm mới: Giá trị quyền lợi/phúc lợi được hưởng
        [Note]           NVARCHAR(300)  NULL,
        [ReleaseDate]    DATE           NULL,
        [ExpirationDate] DATE           NULL,
        [IsDeleted]      BIT            NULL CONSTRAINT [DF_EmpPolicy_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_EmployeePolicy] PRIMARY KEY CLUSTERED ([IsOnly] ASC, [IdEmployee] ASC, [IdPolicy] ASC),
        CONSTRAINT [FK_EmployeePolicy_CompanyPolicy]       FOREIGN KEY ([IdPolicy])   REFERENCES [dbo].[CompanyPolicy] ([Id]),
        CONSTRAINT [FK_EmployeePolicy_EmployeeInformation] FOREIGN KEY ([IdEmployee]) REFERENCES [dbo].[EmployeeInformation] ([Id])
    );
END
GO

-- Giữ nguyên bảng gốc [EmployeePosition] (lịch sử bổ nhiệm chức vụ theo thời gian) và thêm [IsPrimary].
IF OBJECT_ID(N'[dbo].[EmployeePosition]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeePosition] (
        [IsOnly]         INT         NOT NULL,
        [IdEmployee]     VARCHAR(12) NOT NULL,
        [IdPosition]     VARCHAR(10) NOT NULL,
        [IsPrimary]      BIT         NOT NULL CONSTRAINT [DF_EmpPosition_IsPrimary] DEFAULT (1), -- Thêm mới: Chức vụ kiêm nhiệm hay chính
        [ReleaseDate]    DATE        NULL,
        [ExpirationDate] DATE        NULL,
        [IsDeleted]      BIT         NULL CONSTRAINT [DF_EmpPosition_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_EmployeePosition] PRIMARY KEY CLUSTERED ([IsOnly] ASC, [IdEmployee] ASC, [IdPosition] ASC),
        CONSTRAINT [FK_EmployeePosition_CompanyPosition]     FOREIGN KEY ([IdPosition]) REFERENCES [dbo].[CompanyPosition] ([Id]),
        CONSTRAINT [FK_EmployeePosition_EmployeeInformation] FOREIGN KEY ([IdEmployee]) REFERENCES [dbo].[EmployeeInformation] ([Id])
    );
END
GO

-- Thêm mới: Bảng [EmployeeDepartmentHistory] lưu lịch sử điều chuyển phòng ban có hiệu lực theo ngày (mô hình Effective-Dated của OrangeHRM/Frappe HR).
IF OBJECT_ID(N'[dbo].[EmployeeDepartmentHistory]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeDepartmentHistory] (
        [HistoryId]       INT           IDENTITY(1,1) NOT NULL,
        [IdEmployee]      VARCHAR(12)   NOT NULL,
        [IdDepartment]    VARCHAR(10)   NOT NULL,
        [EffectiveFrom]   DATE          NOT NULL,
        [EffectiveTo]     DATE          NULL,
        [TransferReason]  NVARCHAR(300) NULL,
        [DecisionNo]      VARCHAR(50)   NULL, -- Số quyết định điều chuyển
        [CreateTime]      DATETIME      NOT NULL CONSTRAINT [DF_EmpDeptHist_CreateTime] DEFAULT (GETDATE()),
        [UpdateBy]        VARCHAR(12)   NULL,
        CONSTRAINT [PK_EmployeeDepartmentHistory] PRIMARY KEY CLUSTERED ([HistoryId] ASC),
        CONSTRAINT [FK_EmpDeptHist_Employee]   FOREIGN KEY ([IdEmployee])   REFERENCES [dbo].[EmployeeInformation] ([Id]),
        CONSTRAINT [FK_EmpDeptHist_Department] FOREIGN KEY ([IdDepartment]) REFERENCES [dbo].[Department] ([Id])
    );
END
GO

-- Giữ nguyên 5 bảng kỹ năng & ngoại ngữ gốc ([Category], [Technology], [CategoryEmployee], [ForeignLanguage], [EmployeeLanguage])
-- và nâng cấp [DisplayName] từ nchar(10) lên nvarchar(150) để hiển thị đúng tiếng Việt.
IF OBJECT_ID(N'[dbo].[Category]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Category] (
        [IsOnly]      INT           NOT NULL,
        [CreateTime]  DATETIME      NULL CONSTRAINT [DF_Category_CreateTime] DEFAULT (GETDATE()),
        [UpdateBy]    VARCHAR(12)   NULL,
        [DisplayName] NVARCHAR(150) NOT NULL, -- Sửa từ nchar(10) -> nvarchar(150)
        [IsDeleted]   BIT           NULL CONSTRAINT [DF_Category_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_Category] PRIMARY KEY CLUSTERED ([IsOnly] ASC)
    );
END
GO

IF OBJECT_ID(N'[dbo].[Technology]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Technology] (
        [IsOnly]      INT           NOT NULL,
        [IdCatelogy]  INT           NOT NULL, -- Giữ tên cột gốc để tương thích ngược
        [DisplayName] NVARCHAR(100) NOT NULL,
        [IsDeleted]   BIT           NULL CONSTRAINT [DF_Technology_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_Technology] PRIMARY KEY CLUSTERED ([IsOnly] ASC, [IdCatelogy] ASC),
        CONSTRAINT [FK_Technology_Category] FOREIGN KEY ([IdCatelogy]) REFERENCES [dbo].[Category] ([IsOnly])
    );
END
GO

IF OBJECT_ID(N'[dbo].[CategoryEmployee]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[CategoryEmployee] (
        [IsOnly]     INT           NOT NULL,
        [IdEmployee] VARCHAR(12)   NOT NULL,
        [IdCategory] INT           NOT NULL,
        [OrderIndex] INT           NULL,
        [Technology] NVARCHAR(100) NULL,
        [IsDeleted]  BIT           NULL CONSTRAINT [DF_CategoryEmployee_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_CategoryEmployee] PRIMARY KEY CLUSTERED ([IsOnly] ASC, [IdEmployee] ASC, [IdCategory] ASC),
        CONSTRAINT [FK_CategoryEmployee_Category]            FOREIGN KEY ([IdCategory]) REFERENCES [dbo].[Category] ([IsOnly]),
        CONSTRAINT [FK_CategoryEmployee_EmployeeInformation] FOREIGN KEY ([IdEmployee]) REFERENCES [dbo].[EmployeeInformation] ([Id])
    );
END
GO

IF OBJECT_ID(N'[dbo].[ForeignLanguage]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ForeignLanguage] (
        [Id]          VARCHAR(10)   NOT NULL,
        [DisplayName] NVARCHAR(150) NOT NULL, -- Sửa từ nchar(10) -> nvarchar(150)
        [CreateTime]  DATETIME      NULL CONSTRAINT [DF_ForeignLanguage_CreateTime] DEFAULT (GETDATE()),
        [UpdateBy]    VARCHAR(12)   NULL,
        CONSTRAINT [PK_ForeignLanguage_1] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
END
GO

IF OBJECT_ID(N'[dbo].[EmployeeLanguage]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeLanguage] (
        [IsOnly]         INT          NOT NULL,
        [IdEmployee]     VARCHAR(12)  NOT NULL,
        [IdLanguge]      VARCHAR(10)  NOT NULL, -- Giữ tên cột gốc để tương thích ngược
        [Proficiency]    NVARCHAR(50) NULL,     -- Thêm mới: Trình độ (vd: B2, N2, IELTS 7.0)
        [ReleaseDate]    DATE         NULL,
        [ExpirationDate] DATE         NULL,
        CONSTRAINT [PK_EmployeeLanguage_1] PRIMARY KEY CLUSTERED ([IsOnly] ASC, [IdEmployee] ASC, [IdLanguge] ASC),
        CONSTRAINT [FK_EmployeeLanguage_EmployeeInformation] FOREIGN KEY ([IdEmployee]) REFERENCES [dbo].[EmployeeInformation] ([Id]),
        CONSTRAINT [FK_EmployeeLanguage_ForeignLanguage]     FOREIGN KEY ([IdLanguge])  REFERENCES [dbo].[ForeignLanguage] ([Id])
    );
END
GO

-- ============================================================================
-- PHẦN 2: QUẢN LÝ CA LÀM VIỆC & CHẤM CÔNG (SHIFTS & ATTENDANCE)
-- ============================================================================

-- Thêm mới: Bảng [ShiftType] phân loại các nhóm ca làm việc (Hành chính, Ca sáng, Ca chiều, Ca đêm, Ca gãy, Ca xoay).
-- Chỉnh sửa (theo góp ý bổ sung Part-time và Ca gãy): dữ liệu mẫu bổ sung loại [ST_PT] Ca bán thời gian (Part-time); cấu trúc bảng giữ nguyên vì đã gọn.
IF OBJECT_ID(N'[dbo].[ShiftType]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ShiftType] (
        [ShiftTypeId] VARCHAR(10)   NOT NULL,
        [DisplayName] NVARCHAR(100) NOT NULL,
        [Description] NVARCHAR(300) NULL,
        [CreateTime]  DATETIME      NOT NULL CONSTRAINT [DF_ShiftType_CreateTime] DEFAULT (GETDATE()),
        [UpdateBy]    VARCHAR(12)   NULL,
        [IsDeleted]   BIT           NOT NULL CONSTRAINT [DF_ShiftType_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_ShiftType] PRIMARY KEY CLUSTERED ([ShiftTypeId] ASC)
    );
END
GO

-- Thêm mới: Bảng [WorkShift] cấu hình chi tiết giờ vào/ra, phút cho phép đi muộn/về sớm,
-- Chỉnh sửa (tinh gọn theo góp ý của người dùng): bỏ [BreakStartTime]/[BreakEndTime] vì giờ nghỉ giữa ca và các khung giờ
-- của ca gãy/Part-time được lưu chuẩn hóa trong [WorkShiftSegment]; [StartTime]/[EndTime] giữ lại làm giờ bắt đầu/kết thúc tổng của ca.
-- công quy đổi và phụ cấp ca đêm (+30% theo Bộ luật Lao động Việt Nam).
IF OBJECT_ID(N'[dbo].[WorkShift]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[WorkShift] (
        [ShiftId]             VARCHAR(10)   NOT NULL,
        [ShiftTypeId]         VARCHAR(10)   NOT NULL,
        [ShiftCode]           VARCHAR(20)   NOT NULL,
        [DisplayName]         NVARCHAR(100) NOT NULL,
        [StartTime]           TIME(0)       NOT NULL, -- Giờ bắt đầu ca (vd: 08:00:00)
        [EndTime]             TIME(0)       NOT NULL, -- Giờ kết thúc ca (vd: 17:30:00)
        [StandardHours]       DECIMAL(5, 2) NOT NULL CONSTRAINT [DF_WorkShift_StdHours] DEFAULT (8.00),
        [WorkDayCredit]       DECIMAL(4, 2) NOT NULL CONSTRAINT [DF_WorkShift_Credit] DEFAULT (1.00), -- 1.0 = 1 công, 0.5 = nửa công
        [GraceLateMinutes]    INT           NOT NULL CONSTRAINT [DF_WorkShift_GraceLate] DEFAULT (10),
        [GraceEarlyMinutes]   INT           NOT NULL CONSTRAINT [DF_WorkShift_GraceEarly] DEFAULT (5),
        [IsOvernight]         BIT           NOT NULL CONSTRAINT [DF_WorkShift_Overnight] DEFAULT (0), -- Ca qua đêm (vd: 22:00 - 06:00)
        [NightShiftBonusRate] DECIMAL(5, 4) NOT NULL CONSTRAINT [DF_WorkShift_NightRate] DEFAULT (0.0000), -- Ca đêm = 0.3000 (+30%)
        [CreateTime]          DATETIME      NOT NULL CONSTRAINT [DF_WorkShift_CreateTime] DEFAULT (GETDATE()),
        [UpdateBy]            VARCHAR(12)   NULL,
        [IsDeleted]           BIT           NOT NULL CONSTRAINT [DF_WorkShift_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_WorkShift] PRIMARY KEY CLUSTERED ([ShiftId] ASC),
        CONSTRAINT [UQ_WorkShift_Code] UNIQUE ([ShiftCode]),
        CONSTRAINT [FK_WorkShift_ShiftType] FOREIGN KEY ([ShiftTypeId]) REFERENCES [dbo].[ShiftType] ([ShiftTypeId])
    );
END
GO

-- Thêm mới theo góp ý của người dùng (bổ sung ca Part-time và Ca gãy):
-- Bảng [WorkShiftSegment] lưu từng khung giờ làm việc của một ca, chuẩn hóa thay vì thêm cột SecondStartTime/SecondEndTime.
--   - Ca thường / Part-time: 1 khung giờ.
--   - Ca hành chính có nghỉ trưa: 2 khung giờ (sáng + chiều).
--   - Ca gãy: 2 khung giờ tách rời trong ngày.
-- Nhờ vậy [WorkShift] không cần thêm cột giờ thứ hai và [vw_WorkShiftDetail] ghép được đầy đủ các khung giờ.
IF OBJECT_ID(N'[dbo].[WorkShiftSegment]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[WorkShiftSegment] (
        [SegmentId]    INT       IDENTITY(1,1) NOT NULL,
        [ShiftId]      VARCHAR(10) NOT NULL, -- FK -> [WorkShift].[ShiftId]
        [SegmentOrder] TINYINT   NOT NULL,   -- 1 = khung giờ đầu, 2 = khung giờ thứ hai
        [StartTime]    TIME(0)   NOT NULL,
        [EndTime]      TIME(0)   NOT NULL,
        [IsOvernight]  BIT       NOT NULL CONSTRAINT [DF_WorkShiftSegment_Overnight] DEFAULT (0), -- Khung giờ kết thúc sang ngày hôm sau
        CONSTRAINT [PK_WorkShiftSegment] PRIMARY KEY CLUSTERED ([SegmentId] ASC),
        CONSTRAINT [UQ_WorkShiftSegment_ShiftOrder] UNIQUE ([ShiftId], [SegmentOrder]),
        CONSTRAINT [FK_WorkShiftSegment_WorkShift] FOREIGN KEY ([ShiftId]) REFERENCES [dbo].[WorkShift] ([ShiftId]),
        CONSTRAINT [CK_WorkShiftSegment_Order] CHECK ([SegmentOrder] BETWEEN 1 AND 4)
    );
END
GO

-- Thêm mới: Bảng [EmployeeShiftSchedule] phân ca làm việc cho từng nhân viên theo ngày (hỗ trợ ca xoay/linh hoạt).
IF OBJECT_ID(N'[dbo].[EmployeeShiftSchedule]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeShiftSchedule] (
        [ScheduleId]  BIGINT        IDENTITY(1,1) NOT NULL,
        [IdEmployee]  VARCHAR(12)   NOT NULL,
        [ShiftId]     VARCHAR(10)   NOT NULL,
        [WorkDate]    DATE          NOT NULL,
        [IsDayOff]    BIT           NOT NULL CONSTRAINT [DF_EmpShiftSched_DayOff] DEFAULT (0),
        [Note]        NVARCHAR(250) NULL,
        [CreateTime]  DATETIME      NOT NULL CONSTRAINT [DF_EmpShiftSched_CreateTime] DEFAULT (GETDATE()),
        [UpdateBy]    VARCHAR(12)   NULL,
        CONSTRAINT [PK_EmployeeShiftSchedule] PRIMARY KEY CLUSTERED ([ScheduleId] ASC),
        CONSTRAINT [UQ_EmployeeShiftSchedule_EmpDateShift] UNIQUE ([IdEmployee], [WorkDate], [ShiftId]),
        CONSTRAINT [FK_EmpShiftSched_Employee] FOREIGN KEY ([IdEmployee]) REFERENCES [dbo].[EmployeeInformation] ([Id]),
        CONSTRAINT [FK_EmpShiftSched_Shift]    FOREIGN KEY ([ShiftId])    REFERENCES [dbo].[WorkShift] ([ShiftId])
    );
END
GO

-- Thêm mới: Bảng [AttendanceLog] ghi nhận chi tiết thời gian chấm công vào/ra theo từng ca làm việc.
IF OBJECT_ID(N'[dbo].[AttendanceLog]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AttendanceLog] (
        [AttendanceId]      BIGINT        IDENTITY(1,1) NOT NULL,
        [IdEmployee]        VARCHAR(12)   NOT NULL,
        [ShiftId]           VARCHAR(10)   NOT NULL,
        [WorkDate]          DATE          NOT NULL,
        [CheckInTime]       DATETIME2(0)  NULL,
        [CheckOutTime]      DATETIME2(0)  NULL,
        [CheckInMethod]     VARCHAR(20)   NOT NULL CONSTRAINT [DF_AttLog_Method] DEFAULT ('App'), -- Biometric, FaceID, QR, App, Manual
        [LateMinutes]       INT           NOT NULL CONSTRAINT [DF_AttLog_Late] DEFAULT (0),
        [EarlyLeaveMinutes] INT           NOT NULL CONSTRAINT [DF_AttLog_Early] DEFAULT (0),
        [WorkedHours]       DECIMAL(5, 2) NOT NULL CONSTRAINT [DF_AttLog_Worked] DEFAULT (0),
        [OvertimeHours]     DECIMAL(5, 2) NOT NULL CONSTRAINT [DF_AttLog_OT] DEFAULT (0),
        [OvertimeType]      VARCHAR(20)   NULL, -- Weekday (150%), Weekend (200%), Holiday (300%)
        [NightHours]        DECIMAL(5, 2) NOT NULL CONSTRAINT [DF_AttLog_Night] DEFAULT (0),
        [WorkDayEarned]     DECIMAL(4, 2) NOT NULL CONSTRAINT [DF_AttLog_Earned] DEFAULT (0),
        [AttendanceStatus]  VARCHAR(20)   NOT NULL CONSTRAINT [DF_AttLog_Status] DEFAULT ('Present'), -- Present, Late, EarlyLeave, Absent, Leave, Holiday, BusinessTrip
        [Note]              NVARCHAR(300) NULL,
        [CreateTime]        DATETIME      NOT NULL CONSTRAINT [DF_AttLog_CreateTime] DEFAULT (GETDATE()),
        [UpdateTime]        DATETIME      NULL,
        [UpdateBy]          VARCHAR(12)   NULL,
        CONSTRAINT [PK_AttendanceLog] PRIMARY KEY CLUSTERED ([AttendanceId] ASC),
        CONSTRAINT [FK_AttendanceLog_Employee] FOREIGN KEY ([IdEmployee]) REFERENCES [dbo].[EmployeeInformation] ([Id]),
        CONSTRAINT [FK_AttendanceLog_Shift]    FOREIGN KEY ([ShiftId])    REFERENCES [dbo].[WorkShift] ([ShiftId]),
        CONSTRAINT [CK_AttendanceLog_Status]   CHECK ([AttendanceStatus] IN ('Present', 'Late', 'EarlyLeave', 'Absent', 'Leave', 'Holiday', 'BusinessTrip')),
        CONSTRAINT [CK_AttendanceLog_OTType]   CHECK ([OvertimeType] IS NULL OR [OvertimeType] IN ('Weekday', 'Weekend', 'Holiday'))
    );

    CREATE NONCLUSTERED INDEX [IX_AttendanceLog_Emp_Date]
        ON [dbo].[AttendanceLog] ([IdEmployee], [WorkDate]);
END
GO

-- Chỉnh sửa từ bảng gốc [Timesheet] (bảng tổng hợp công theo kỳ/ngày):
--   - Nâng cấp [WorkDay], [TotalWorkDay], [Absent], [Holiday], [UnpaidLeave] từ decimal(18,0) lên decimal(10,2)
--     để lưu được công lẻ (vd: 0.5 ngày công).
--   - Nâng cấp [TimeSheetJSON] từ nvarchar(50) lên nvarchar(max) để chứa đủ dữ liệu JSON chấm công cả tháng.
--   - Bổ sung [ShiftId], [OvertimeWeekdayHours], [OvertimeWeekendHours], [OvertimeHolidayHours], [NightShiftHours], [LateCount].
IF OBJECT_ID(N'[dbo].[Timesheet]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Timesheet] (
        [IsOnly]               INT            NOT NULL,
        [IdEmployee]           VARCHAR(12)    NOT NULL,
        [ShiftId]              VARCHAR(10)    NULL, -- Thêm mới: Ca làm việc chính trong kỳ
        [WorkdayIn]            DATETIME       NULL,
        [WorkdayOut]           DATETIME       NULL,
        [WorkDay]              DECIMAL(10, 2) NULL, -- Sửa từ decimal(18,0) -> decimal(10,2)
        [TotalWorkDay]         DECIMAL(10, 2) NULL, -- Sửa từ decimal(18,0) -> decimal(10,2)
        [Absent]               DECIMAL(10, 2) NULL, -- Sửa từ decimal(18,0) -> decimal(10,2)
        [Holiday]              DECIMAL(10, 2) NULL, -- Sửa từ decimal(18,0) -> decimal(10,2)
        [UnpaidLeave]          DECIMAL(10, 2) NULL, -- Sửa từ decimal(18,0) -> decimal(10,2)
        [OvertimeWeekdayHours] DECIMAL(10, 2) NOT NULL CONSTRAINT [DF_Timesheet_OTWeek] DEFAULT (0), -- Thêm mới: Giờ OT ngày thường (150%)
        [OvertimeWeekendHours] DECIMAL(10, 2) NOT NULL CONSTRAINT [DF_Timesheet_OTEnd]  DEFAULT (0), -- Thêm mới: Giờ OT cuối tuần (200%)
        [OvertimeHolidayHours] DECIMAL(10, 2) NOT NULL CONSTRAINT [DF_Timesheet_OTHol]  DEFAULT (0), -- Thêm mới: Giờ OT lễ/Tết (300%)
        [NightShiftHours]      DECIMAL(10, 2) NOT NULL CONSTRAINT [DF_Timesheet_Night]  DEFAULT (0), -- Thêm mới: Giờ làm ca đêm (+30%)
        [LateCount]            INT            NOT NULL CONSTRAINT [DF_Timesheet_Late]   DEFAULT (0), -- Thêm mới: Số lần đi muộn
        [TimeSheetJSON]        NVARCHAR(MAX)  NULL, -- Sửa từ nvarchar(50) -> nvarchar(max)
        [Date]                 DATE           NULL, -- Ngày đại diện kỳ công (vd: ngày 01 của tháng)
        [IsDeleted]            BIT            NULL CONSTRAINT [DF_Timesheet_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_Timesheet] PRIMARY KEY CLUSTERED ([IsOnly] ASC, [IdEmployee] ASC),
        CONSTRAINT [FK_Timesheet_EmployeeInformation] FOREIGN KEY ([IdEmployee]) REFERENCES [dbo].[EmployeeInformation] ([Id]),
        CONSTRAINT [FK_Timesheet_WorkShift]           FOREIGN KEY ([ShiftId])    REFERENCES [dbo].[WorkShift] ([ShiftId])
    );
END
GO

-- Thêm mới: Bảng [PublicHoliday] quản lý các ngày nghỉ lễ, Tết hưởng nguyên lương theo luật Việt Nam.
IF OBJECT_ID(N'[dbo].[PublicHoliday]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[PublicHoliday] (
        [HolidayId]   INT           IDENTITY(1,1) NOT NULL,
        [HolidayDate] DATE          NOT NULL,
        [HolidayName] NVARCHAR(150) NOT NULL,
        [IsPaid]      BIT           NOT NULL CONSTRAINT [DF_PublicHoliday_Paid] DEFAULT (1),
        [YearNum]     SMALLINT      NOT NULL,
        CONSTRAINT [PK_PublicHoliday] PRIMARY KEY CLUSTERED ([HolidayId] ASC),
        CONSTRAINT [UQ_PublicHoliday_Date] UNIQUE ([HolidayDate])
    );
END
GO

-- Thêm mới: Bảng [LeaveType], [LeaveRequest] và [OvertimeRequest] quản lý đơn nghỉ phép và đăng ký tăng ca.
IF OBJECT_ID(N'[dbo].[LeaveType]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[LeaveType] (
        [LeaveTypeId]  VARCHAR(10)   NOT NULL,
        [DisplayName]  NVARCHAR(100) NOT NULL,
        [IsPaid]       BIT           NOT NULL CONSTRAINT [DF_LeaveType_Paid] DEFAULT (1),
        [MaxDaysYear]  DECIMAL(5, 2) NULL,
        [IsDeleted]    BIT           NOT NULL CONSTRAINT [DF_LeaveType_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_LeaveType] PRIMARY KEY CLUSTERED ([LeaveTypeId] ASC)
    );
END
GO

IF OBJECT_ID(N'[dbo].[LeaveRequest]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[LeaveRequest] (
        [LeaveRequestId] BIGINT        IDENTITY(1,1) NOT NULL,
        [IdEmployee]     VARCHAR(12)   NOT NULL,
        [LeaveTypeId]    VARCHAR(10)   NOT NULL,
        [FromDate]       DATE          NOT NULL,
        [ToDate]         DATE          NOT NULL,
        [TotalDays]      DECIMAL(5, 2) NOT NULL,
        [Reason]         NVARCHAR(500) NULL,
        [Status]         VARCHAR(20)   NOT NULL CONSTRAINT [DF_LeaveReq_Status] DEFAULT ('Pending'), -- Pending, Approved, Rejected, Cancelled
        [ApprovedBy]     VARCHAR(12)   NULL,
        [ApprovedAt]     DATETIME      NULL,
        [CreateTime]     DATETIME      NOT NULL CONSTRAINT [DF_LeaveReq_CreateTime] DEFAULT (GETDATE()),
        CONSTRAINT [PK_LeaveRequest] PRIMARY KEY CLUSTERED ([LeaveRequestId] ASC),
        CONSTRAINT [FK_LeaveReq_Employee]  FOREIGN KEY ([IdEmployee])  REFERENCES [dbo].[EmployeeInformation] ([Id]),
        CONSTRAINT [FK_LeaveReq_LeaveType] FOREIGN KEY ([LeaveTypeId]) REFERENCES [dbo].[LeaveType] ([LeaveTypeId]),
        CONSTRAINT [FK_LeaveReq_Approver]  FOREIGN KEY ([ApprovedBy])  REFERENCES [dbo].[EmployeeInformation] ([Id]),
        CONSTRAINT [CK_LeaveReq_Status]    CHECK ([Status] IN ('Pending', 'Approved', 'Rejected', 'Cancelled'))
    );
END
GO

IF OBJECT_ID(N'[dbo].[OvertimeRequest]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[OvertimeRequest] (
        [OvertimeRequestId] BIGINT        IDENTITY(1,1) NOT NULL,
        [IdEmployee]        VARCHAR(12)   NOT NULL,
        [WorkDate]          DATE          NOT NULL,
        [FromTime]          TIME(0)       NOT NULL,
        [ToTime]            TIME(0)       NOT NULL,
        [OvertimeHours]     DECIMAL(5, 2) NOT NULL,
        [OvertimeType]      VARCHAR(20)   NOT NULL, -- Weekday, Weekend, Holiday
        [IsNightOvertime]   BIT           NOT NULL CONSTRAINT [DF_OTReq_IsNight] DEFAULT (0),
        [Reason]            NVARCHAR(500) NULL,
        [Status]            VARCHAR(20)   NOT NULL CONSTRAINT [DF_OTReq_Status] DEFAULT ('Pending'),
        [ApprovedBy]        VARCHAR(12)   NULL,
        [ApprovedAt]        DATETIME      NULL,
        [CreateTime]        DATETIME      NOT NULL CONSTRAINT [DF_OTReq_CreateTime] DEFAULT (GETDATE()),
        CONSTRAINT [PK_OvertimeRequest] PRIMARY KEY CLUSTERED ([OvertimeRequestId] ASC),
        CONSTRAINT [FK_OTReq_Employee] FOREIGN KEY ([IdEmployee]) REFERENCES [dbo].[EmployeeInformation] ([Id]),
        CONSTRAINT [FK_OTReq_Approver] FOREIGN KEY ([ApprovedBy]) REFERENCES [dbo].[EmployeeInformation] ([Id]),
        CONSTRAINT [CK_OTReq_Type]     CHECK ([OvertimeType] IN ('Weekday', 'Weekend', 'Holiday')),
        CONSTRAINT [CK_OTReq_Status]   CHECK ([Status] IN ('Pending', 'Approved', 'Rejected', 'Cancelled'))
    );
END
GO

-- ============================================================================
-- PHẦN 3: TO-DO TASK THEO CẤP BẬC / PHÒNG BAN
-- Quy trình bắt buộc 3 bước:
--   1. Assigned  (Nhiệm vụ được giao)
--   2. Testing   (Kiểm thử)
--   3. Completed (Hoàn thành - đánh giá thang điểm 10 tương đương 5 sao)
-- ============================================================================

-- Thêm mới: Bảng [TodoTask] hỗ trợ cây nhiệm vụ giao xuống theo cấp bậc hoặc phòng ban,
-- kiểm soát chặt 3 bước trạng thái và tự tính cột [StarRating] (0.00 - 5.00 sao) từ [Score10].
IF OBJECT_ID(N'[dbo].[TodoTask]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[TodoTask] (
        [TaskId]                UNIQUEIDENTIFIER NOT NULL CONSTRAINT [DF_TodoTask_Id] DEFAULT (NEWSEQUENTIALID()),
        [TaskCode]              VARCHAR(20)      NOT NULL,
        [Title]                 NVARCHAR(250)    NOT NULL,
        [Description]           NVARCHAR(MAX)    NULL,
        [ParentTaskId]          UNIQUEIDENTIFIER NULL, -- Giao việc phân rã từ cấp trên xuống cấp dưới
        [AssignedByEmployeeId]  VARCHAR(12)      NOT NULL, -- Người giao việc (cấp trên)
        [AssignedToEmployeeId]  VARCHAR(12)      NULL,     -- Nhân viên trực tiếp thực hiện
        [AssignedDepartmentId]  VARCHAR(10)      NULL,     -- Phòng ban nhận nhiệm vụ
        [HierarchyLevel]        TINYINT          NOT NULL CONSTRAINT [DF_TodoTask_Level] DEFAULT (1), -- Cấp bậc giao việc
        [Priority]              TINYINT          NOT NULL CONSTRAINT [DF_TodoTask_Priority] DEFAULT (2), -- 1=Thấp, 2=TB, 3=Cao, 4=Khẩn cấp
        [Weight]                DECIMAL(5, 2)    NOT NULL CONSTRAINT [DF_TodoTask_Weight] DEFAULT (1.00), -- Trọng số phục vụ tính KPI
        [Status]                VARCHAR(20)      NOT NULL CONSTRAINT [DF_TodoTask_Status] DEFAULT ('Assigned'),
        -- Bước 2: Kiểm thử (Testing)
        [TesterEmployeeId]      VARCHAR(12)      NULL,
        [TestedAt]              DATETIME         NULL,
        [TestResult]            VARCHAR(20)      NULL, -- Passed (Đạt), Returned (Trả lại sửa)
        [TestNote]              NVARCHAR(1000)   NULL,
        -- Bước 3: Hoàn thành & Đánh giá thang điểm 10 tương đương 5 sao
        [Score10]               DECIMAL(4, 2)    NULL, -- Thang điểm 0.00 -> 10.00
        [StarRating]            AS (CAST(ROUND([Score10] / 2.0, 2) AS DECIMAL(3, 2))) PERSISTED, -- Quy đổi tự động 0.00 -> 5.00 sao
        [EvaluatedByEmployeeId] VARCHAR(12)      NULL,
        [EvaluatedAt]           DATETIME         NULL,
        [EvaluationComment]     NVARCHAR(1000)   NULL,
        [StartDate]             DATETIME         NULL,
        [DueDate]               DATETIME         NULL,
        [CompletedAt]           DATETIME         NULL,
        [CreateTime]            DATETIME         NOT NULL CONSTRAINT [DF_TodoTask_CreateTime] DEFAULT (GETDATE()),
        [UpdateTime]            DATETIME         NULL,
        [UpdateBy]              VARCHAR(12)      NULL,
        [IsDeleted]             BIT              NOT NULL CONSTRAINT [DF_TodoTask_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_TodoTask] PRIMARY KEY CLUSTERED ([TaskId] ASC),
        CONSTRAINT [UQ_TodoTask_Code] UNIQUE ([TaskCode]),
        CONSTRAINT [FK_TodoTask_Parent]      FOREIGN KEY ([ParentTaskId])          REFERENCES [dbo].[TodoTask] ([TaskId]),
        CONSTRAINT [FK_TodoTask_AssignedBy]  FOREIGN KEY ([AssignedByEmployeeId])  REFERENCES [dbo].[EmployeeInformation] ([Id]),
        CONSTRAINT [FK_TodoTask_AssignedTo]  FOREIGN KEY ([AssignedToEmployeeId])  REFERENCES [dbo].[EmployeeInformation] ([Id]),
        CONSTRAINT [FK_TodoTask_Department]  FOREIGN KEY ([AssignedDepartmentId])  REFERENCES [dbo].[Department] ([Id]),
        CONSTRAINT [FK_TodoTask_Tester]      FOREIGN KEY ([TesterEmployeeId])      REFERENCES [dbo].[EmployeeInformation] ([Id]),
        CONSTRAINT [FK_TodoTask_Evaluator]   FOREIGN KEY ([EvaluatedByEmployeeId]) REFERENCES [dbo].[EmployeeInformation] ([Id]),
        CONSTRAINT [CK_TodoTask_Status]      CHECK ([Status] IN ('Assigned', 'Testing', 'Completed')),
        CONSTRAINT [CK_TodoTask_Priority]    CHECK ([Priority] BETWEEN 1 AND 4),
        CONSTRAINT [CK_TodoTask_Weight]      CHECK ([Weight] > 0),
        CONSTRAINT [CK_TodoTask_TestResult]  CHECK ([TestResult] IS NULL OR [TestResult] IN ('Passed', 'Returned')),
        CONSTRAINT [CK_TodoTask_Score10]     CHECK ([Score10] IS NULL OR ([Score10] >= 0 AND [Score10] <= 10))
    );

    CREATE NONCLUSTERED INDEX [IX_TodoTask_Assignee_Status]
        ON [dbo].[TodoTask] ([AssignedToEmployeeId], [Status], [DueDate])
        WHERE [IsDeleted] = 0;

    CREATE NONCLUSTERED INDEX [IX_TodoTask_Department_Status]
        ON [dbo].[TodoTask] ([AssignedDepartmentId], [Status])
        WHERE [IsDeleted] = 0;
END
GO

-- Thêm mới: Bảng [TodoTaskHistory] ghi vết mọi lần chuyển bước (Assigned -> Testing -> Completed hoặc trả lại).
IF OBJECT_ID(N'[dbo].[TodoTaskHistory]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[TodoTaskHistory] (
        [HistoryId]  BIGINT           IDENTITY(1,1) NOT NULL,
        [TaskId]     UNIQUEIDENTIFIER NOT NULL,
        [FromStatus] VARCHAR(20)      NULL,
        [ToStatus]   VARCHAR(20)      NOT NULL,
        [ChangedBy]  VARCHAR(12)      NOT NULL,
        [Note]       NVARCHAR(1000)   NULL,
        [ChangedAt]  DATETIME         NOT NULL CONSTRAINT [DF_TodoTaskHist_ChangedAt] DEFAULT (GETDATE()),
        CONSTRAINT [PK_TodoTaskHistory] PRIMARY KEY CLUSTERED ([HistoryId] ASC),
        CONSTRAINT [FK_TodoTaskHist_Task]     FOREIGN KEY ([TaskId])    REFERENCES [dbo].[TodoTask] ([TaskId]),
        CONSTRAINT [FK_TodoTaskHist_Employee] FOREIGN KEY ([ChangedBy]) REFERENCES [dbo].[EmployeeInformation] ([Id]),
        CONSTRAINT [CK_TodoTaskHist_ToStatus] CHECK ([ToStatus] IN ('Assigned', 'Testing', 'Completed'))
    );
END
GO

-- Thêm mới: Bảng [TodoTaskComment] cho phép trao đổi trực tiếp trên từng nhiệm vụ.
IF OBJECT_ID(N'[dbo].[TodoTaskComment]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[TodoTaskComment] (
        [CommentId]  BIGINT           IDENTITY(1,1) NOT NULL,
        [TaskId]     UNIQUEIDENTIFIER NOT NULL,
        [IdEmployee] VARCHAR(12)      NOT NULL,
        [Content]    NVARCHAR(2000)   NOT NULL,
        [CreateTime] DATETIME         NOT NULL CONSTRAINT [DF_TodoTaskCmt_CreateTime] DEFAULT (GETDATE()),
        [IsDeleted]  BIT              NOT NULL CONSTRAINT [DF_TodoTaskCmt_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_TodoTaskComment] PRIMARY KEY CLUSTERED ([CommentId] ASC),
        CONSTRAINT [FK_TodoTaskCmt_Task]     FOREIGN KEY ([TaskId])     REFERENCES [dbo].[TodoTask] ([TaskId]),
        CONSTRAINT [FK_TodoTaskCmt_Employee] FOREIGN KEY ([IdEmployee]) REFERENCES [dbo].[EmployeeInformation] ([Id])
    );
END
GO

-- ============================================================================
-- PHẦN 4: TÍNH LƯƠNG CHUẨN VIỆT NAM & KPI TẠM TÍNH THEO TO-DO TASK
-- ============================================================================

-- Thêm mới: Bảng [VnPayrollConfig] cấu hình các thông số luật lao động, BHXH/BHYT/BHTN và thuế TNCN Việt Nam
-- có ngày hiệu lực để dễ dàng cập nhật khi Nhà nước thay đổi lương cơ sở / mức giảm trừ gia cảnh mà không cần sửa code.
IF OBJECT_ID(N'[dbo].[VnPayrollConfig]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[VnPayrollConfig] (
        [ConfigId]                INT            IDENTITY(1,1) NOT NULL,
        [ConfigName]              NVARCHAR(150)  NOT NULL,
        [EffectiveFrom]           DATE           NOT NULL,
        [EffectiveTo]             DATE           NULL,
        [BaseReferenceSalary]     DECIMAL(18, 2) NOT NULL, -- Lương cơ sở / mức tham chiếu (vd: 2.340.000 VNĐ)
        [SocialHealthCapFactor]   INT            NOT NULL CONSTRAINT [DF_VnPayCfg_CapFactor] DEFAULT (20), -- Trần BHXH/BHYT = 20 x lương cơ sở
        [Region1MinWage]          DECIMAL(18, 2) NOT NULL, -- Lương tối thiểu Vùng 1 (vd: 4.960.000 VNĐ -> trần BHTN = 20 x Vùng 1)
        [PersonalDeduction]       DECIMAL(18, 2) NOT NULL, -- Giảm trừ bản thân (11.000.000 VNĐ; dễ cập nhật nếu lên 15.500.000)
        [DependentDeduction]      DECIMAL(18, 2) NOT NULL, -- Giảm trừ người phụ thuộc (4.400.000 VNĐ; dễ cập nhật nếu lên 6.200.000)
        [EmpSocialInsRate]        DECIMAL(5, 4)  NOT NULL CONSTRAINT [DF_VnPayCfg_EmpSI] DEFAULT (0.0800), -- NLĐ BHXH 8%
        [EmpHealthInsRate]        DECIMAL(5, 4)  NOT NULL CONSTRAINT [DF_VnPayCfg_EmpHI] DEFAULT (0.0150), -- NLĐ BHYT 1.5%
        [EmpUnempInsRate]         DECIMAL(5, 4)  NOT NULL CONSTRAINT [DF_VnPayCfg_EmpUI] DEFAULT (0.0100), -- NLĐ BHTN 1%
        [ErSocialInsRate]         DECIMAL(5, 4)  NOT NULL CONSTRAINT [DF_VnPayCfg_ErSI]  DEFAULT (0.1750), -- DN BHXH 17.5% (gồm 0.5% TNLĐ-BNN)
        [ErHealthInsRate]         DECIMAL(5, 4)  NOT NULL CONSTRAINT [DF_VnPayCfg_ErHI]  DEFAULT (0.0300), -- DN BHYT 3%
        [ErUnempInsRate]          DECIMAL(5, 4)  NOT NULL CONSTRAINT [DF_VnPayCfg_ErUI]  DEFAULT (0.0100), -- DN BHTN 1%
        [TradeUnionRate]          DECIMAL(5, 4)  NOT NULL CONSTRAINT [DF_VnPayCfg_TU]    DEFAULT (0.0200), -- Kinh phí công đoàn DN 2%
        [OtWeekdayMultiplier]     DECIMAL(4, 2)  NOT NULL CONSTRAINT [DF_VnPayCfg_OtWk]  DEFAULT (1.50),   -- OT ngày thường 150%
        [OtWeekendMultiplier]     DECIMAL(4, 2)  NOT NULL CONSTRAINT [DF_VnPayCfg_OtWe]  DEFAULT (2.00),   -- OT ngày nghỉ hàng tuần 200%
        [OtHolidayMultiplier]     DECIMAL(4, 2)  NOT NULL CONSTRAINT [DF_VnPayCfg_OtHo]  DEFAULT (3.00),   -- OT ngày lễ, Tết 300%
        [NightShiftExtraRate]     DECIMAL(4, 2)  NOT NULL CONSTRAINT [DF_VnPayCfg_Night] DEFAULT (0.30),   -- Phụ cấp làm đêm +30%
        [StandardWorkDaysPerMonth] DECIMAL(4, 2) NOT NULL CONSTRAINT [DF_VnPayCfg_StdD]  DEFAULT (26.00),  -- Hoặc 22 ngày tùy doanh nghiệp
        [StandardHoursPerDay]     DECIMAL(4, 2)  NOT NULL CONSTRAINT [DF_VnPayCfg_StdH]  DEFAULT (8.00),
        [IsActive]                BIT            NOT NULL CONSTRAINT [DF_VnPayCfg_Active] DEFAULT (1),
        [CreateTime]              DATETIME       NOT NULL CONSTRAINT [DF_VnPayCfg_CreateTime] DEFAULT (GETDATE()),
        CONSTRAINT [PK_VnPayrollConfig] PRIMARY KEY CLUSTERED ([ConfigId] ASC)
    );
END
GO

-- Thêm mới: Bảng [VnPitTaxBracket] lưu biểu thuế TNCN lũy tiến từng phần (7 bậc theo Luật Thuế TNCN Việt Nam).
IF OBJECT_ID(N'[dbo].[VnPitTaxBracket]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[VnPitTaxBracket] (
        [BracketId]      INT            IDENTITY(1,1) NOT NULL,
        [ConfigId]       INT            NOT NULL,
        [BracketNo]      TINYINT        NOT NULL, -- Bậc 1..7
        [FromAmount]     DECIMAL(18, 2) NOT NULL, -- Thu nhập tính thuế từ (VNĐ/tháng)
        [ToAmount]       DECIMAL(18, 2) NULL,     -- Đến (NULL = không giới hạn, bậc cao nhất)
        [TaxRate]        DECIMAL(5, 4)  NOT NULL, -- 0.05, 0.10, 0.15, 0.20, 0.25, 0.30, 0.35
        [QuickDeduction] DECIMAL(18, 2) NOT NULL, -- Số trừ nhanh (VNĐ) theo công thức Tổng cục Thuế
        CONSTRAINT [PK_VnPitTaxBracket] PRIMARY KEY CLUSTERED ([BracketId] ASC),
        CONSTRAINT [UQ_VnPitTaxBracket_CfgNo] UNIQUE ([ConfigId], [BracketNo]),
        CONSTRAINT [FK_VnPitTaxBracket_Config] FOREIGN KEY ([ConfigId]) REFERENCES [dbo].[VnPayrollConfig] ([ConfigId])
    );
END
GO

-- Thêm mới: Bảng [EmployeeContract] quản lý hợp đồng lao động (lương cơ bản, lương đóng BHXH, ngày hiệu lực).
IF OBJECT_ID(N'[dbo].[EmployeeContract]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeContract] (
        [ContractId]       INT            IDENTITY(1,1) NOT NULL,
        [ContractNo]       VARCHAR(30)    NOT NULL,
        [IdEmployee]       VARCHAR(12)    NOT NULL,
        [ContractType]     NVARCHAR(50)   NOT NULL, -- Thử việc, Xác định thời hạn, Không xác định thời hạn
        [BaseSalary]       DECIMAL(18, 2) NOT NULL, -- Lương thỏa thuận
        [InsuranceSalary]  DECIMAL(18, 2) NOT NULL, -- Mức lương làm căn cứ đóng BHXH/BHYT/BHTN
        [KpiBonusBase]     DECIMAL(18, 2) NOT NULL CONSTRAINT [DF_EmpContract_KpiBase] DEFAULT (0), -- Quỹ thưởng KPI chuẩn/tháng
        [RegionCode]       TINYINT        NOT NULL CONSTRAINT [DF_EmpContract_Region] DEFAULT (1), -- Vùng lương 1..4
        [EffectiveFrom]    DATE           NOT NULL,
        [EffectiveTo]      DATE           NULL,
        [IsActive]         BIT            NOT NULL CONSTRAINT [DF_EmpContract_Active] DEFAULT (1),
        [CreateTime]       DATETIME       NOT NULL CONSTRAINT [DF_EmpContract_CreateTime] DEFAULT (GETDATE()),
        [UpdateBy]         VARCHAR(12)    NULL,
        CONSTRAINT [PK_EmployeeContract] PRIMARY KEY CLUSTERED ([ContractId] ASC),
        CONSTRAINT [UQ_EmployeeContract_No] UNIQUE ([ContractNo]),
        CONSTRAINT [FK_EmpContract_Employee] FOREIGN KEY ([IdEmployee]) REFERENCES [dbo].[EmployeeInformation] ([Id])
    );
END
GO

-- Thêm mới: Bảng [EmployeeAllowance] quản lý các khoản phụ cấp (ăn trưa, đi lại, điện thoại, chức vụ...) có phân biệt chịu thuế & đóng BH.
IF OBJECT_ID(N'[dbo].[EmployeeAllowance]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeAllowance] (
        [AllowanceId]        INT            IDENTITY(1,1) NOT NULL,
        [IdEmployee]         VARCHAR(12)    NOT NULL,
        [AllowanceName]      NVARCHAR(100)  NOT NULL,
        [Amount]             DECIMAL(18, 2) NOT NULL,
        [IsTaxable]          BIT            NOT NULL CONSTRAINT [DF_EmpAllow_Tax] DEFAULT (1), -- Vd: Ăn trưa <= 730k miễn thuế TNCN
        [IsInsuranceSubject] BIT            NOT NULL CONSTRAINT [DF_EmpAllow_Ins] DEFAULT (0),
        [EffectiveFrom]      DATE           NOT NULL,
        [EffectiveTo]        DATE           NULL,
        [IsDeleted]          BIT            NOT NULL CONSTRAINT [DF_EmpAllow_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_EmployeeAllowance] PRIMARY KEY CLUSTERED ([AllowanceId] ASC),
        CONSTRAINT [FK_EmpAllow_Employee] FOREIGN KEY ([IdEmployee]) REFERENCES [dbo].[EmployeeInformation] ([Id])
    );
END
GO

-- Thêm mới: Bảng [PayrollPeriod] quản lý kỳ tính lương theo Tháng/Năm và trạng thái chốt kỳ.
IF OBJECT_ID(N'[dbo].[PayrollPeriod]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[PayrollPeriod] (
        [PeriodId]         VARCHAR(10)   NOT NULL, -- Vd: '2026-12'
        [YearNum]          SMALLINT      NOT NULL,
        [MonthNum]         TINYINT       NOT NULL,
        [FromDate]         DATE          NOT NULL,
        [ToDate]           DATE          NOT NULL,
        [StandardWorkDays] DECIMAL(4, 2) NOT NULL CONSTRAINT [DF_PayPeriod_StdDays] DEFAULT (26.00),
        [Status]           VARCHAR(20)   NOT NULL CONSTRAINT [DF_PayPeriod_Status] DEFAULT ('Draft'), -- Draft, Calculated, Approved, Paid
        [CreateTime]       DATETIME      NOT NULL CONSTRAINT [DF_PayPeriod_CreateTime] DEFAULT (GETDATE()),
        [ApprovedBy]       VARCHAR(12)   NULL,
        [ApprovedAt]       DATETIME      NULL,
        CONSTRAINT [PK_PayrollPeriod] PRIMARY KEY CLUSTERED ([PeriodId] ASC),
        CONSTRAINT [UQ_PayrollPeriod_YM] UNIQUE ([YearNum], [MonthNum]),
        CONSTRAINT [CK_PayrollPeriod_Month]  CHECK ([MonthNum] BETWEEN 1 AND 12),
        CONSTRAINT [CK_PayrollPeriod_Status] CHECK ([Status] IN ('Draft', 'Calculated', 'Approved', 'Paid'))
    );
END
GO

-- Thêm mới: Bảng [EmployeeKpiSummary] lưu kết quả KPI theo kỳ, tạm thời tổng hợp trực tiếp từ [TodoTask]
-- dựa trên trọng số [Weight], điểm thang 10 ([Score10]) và tỷ lệ hoàn thành đúng hạn.
IF OBJECT_ID(N'[dbo].[EmployeeKpiSummary]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeKpiSummary] (
        [KpiSummaryId]   BIGINT         IDENTITY(1,1) NOT NULL,
        [PeriodId]       VARCHAR(10)    NOT NULL,
        [IdEmployee]     VARCHAR(12)    NOT NULL,
        [TotalTasks]     INT            NOT NULL CONSTRAINT [DF_KpiSum_Total] DEFAULT (0),
        [CompletedTasks] INT            NOT NULL CONSTRAINT [DF_KpiSum_Comp]  DEFAULT (0),
        [OnTimeTasks]    INT            NOT NULL CONSTRAINT [DF_KpiSum_OnT]   DEFAULT (0),
        [TotalWeight]    DECIMAL(10, 2) NOT NULL CONSTRAINT [DF_KpiSum_Wt]    DEFAULT (0),
        [KpiScore10]     DECIMAL(4, 2)  NOT NULL CONSTRAINT [DF_KpiSum_Sc10]  DEFAULT (0), -- Điểm KPI bình quân gia quyền (0..10)
        [KpiStar5]       AS (CAST(ROUND([KpiScore10] / 2.0, 2) AS DECIMAL(3, 2))) PERSISTED, -- Quy đổi 0..5 sao
        [KpiGrade]       VARCHAR(5)     NULL, -- A+, A, B, C, D
        [KpiBonusRate]   DECIMAL(5, 4)  NOT NULL CONSTRAINT [DF_KpiSum_Rate]  DEFAULT (0), -- Hệ số thưởng KPI (vd: 1.20 = 120%)
        [KpiBonusAmount] DECIMAL(18, 2) NOT NULL CONSTRAINT [DF_KpiSum_Amt]   DEFAULT (0),
        [CalculatedAt]   DATETIME       NOT NULL CONSTRAINT [DF_KpiSum_Calc]  DEFAULT (GETDATE()),
        [CalculatedBy]   VARCHAR(12)    NULL,
        CONSTRAINT [PK_EmployeeKpiSummary] PRIMARY KEY CLUSTERED ([KpiSummaryId] ASC),
        CONSTRAINT [UQ_EmployeeKpiSummary_PeriodEmp] UNIQUE ([PeriodId], [IdEmployee]),
        CONSTRAINT [FK_KpiSum_Period]   FOREIGN KEY ([PeriodId])   REFERENCES [dbo].[PayrollPeriod] ([PeriodId]),
        CONSTRAINT [FK_KpiSum_Employee] FOREIGN KEY ([IdEmployee]) REFERENCES [dbo].[EmployeeInformation] ([Id])
    );
END
GO

-- Chỉnh sửa từ bảng gốc [Pay]:
--   - Bản gốc chưa có Primary Key và chưa có Foreign Key tới [EmployeeInformation]; bổ sung [PK_Pay], [FK_Pay_EmployeeInformation], [FK_Pay_PayrollPeriod].
--   - Đổi [BaseSalary], [Allowance], [Bonus], [PIT], [SocialInsurance], [HealthInsurance] từ money/real sang decimal(18,2)
--     để tính tiền VNĐ chính xác tuyệt đối, không bị sai số dấu phẩy động của kiểu real.
--   - Bổ sung đầy đủ các cột lương chuẩn VN: BHTN, phần BH DN đóng, tiền OT, thưởng KPI, Gross, thu nhập tính thuế, giảm trừ gia cảnh, NetSalary.
IF OBJECT_ID(N'[dbo].[Pay]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[Pay] (
        [Id]                         VARCHAR(20)    NOT NULL, -- Mở rộng từ varchar(10) -> varchar(20) để chứa mã kỳ + mã NV
        [PeriodId]                   VARCHAR(10)    NULL,     -- Thêm mới: Liên kết kỳ lương
        [IdEmployee]                 VARCHAR(12)    NOT NULL,
        [BaseSalary]                 DECIMAL(18, 2) NULL,
        [InsuranceSalary]            DECIMAL(18, 2) NULL,     -- Thêm mới: Lương đóng bảo hiểm sau áp trần
        [TotalWorkDay]               DECIMAL(10, 2) NULL,     -- Sửa từ decimal(18,0) -> decimal(10,2)
        [ActualBasePay]              DECIMAL(18, 2) NULL,     -- Thêm mới: Lương theo ngày công thực tế
        [OvertimePay]                DECIMAL(18, 2) NULL,     -- Thêm mới: Tổng tiền làm thêm giờ & ca đêm
        [Allowance]                  DECIMAL(18, 2) NULL,     -- Tổng phụ cấp chịu thuế
        [NonTaxableAllowance]        DECIMAL(18, 2) NULL,     -- Thêm mới: Phụ cấp miễn thuế (vd: ăn trưa trong định mức)
        [Bonus]                      DECIMAL(18, 2) NULL,     -- Thưởng khác
        [KpiBonus]                   DECIMAL(18, 2) NULL,     -- Thêm mới: Thưởng KPI tính từ To-do Task
        [GrossSalary]                DECIMAL(18, 2) NULL,     -- Thêm mới: Tổng thu nhập trước khấu trừ
        [SocialInsurance]            DECIMAL(18, 2) NULL,     -- Sửa từ real -> decimal(18,2) (NLĐ 8%)
        [HealthInsurance]            DECIMAL(18, 2) NULL,     -- Sửa từ real -> decimal(18,2) (NLĐ 1.5%)
        [UnemploymentInsurance]      DECIMAL(18, 2) NULL,     -- Thêm mới: BHTN NLĐ 1%
        [EmployerSocialInsurance]    DECIMAL(18, 2) NULL,     -- Thêm mới: BHXH DN đóng 17.5%
        [EmployerHealthInsurance]    DECIMAL(18, 2) NULL,     -- Thêm mới: BHYT DN đóng 3%
        [EmployerUnemploymentIns]    DECIMAL(18, 2) NULL,     -- Thêm mới: BHTN DN đóng 1%
        [PersonalDeduction]          DECIMAL(18, 2) NULL,     -- Thêm mới: Giảm trừ bản thân
        [DependentDeduction]         DECIMAL(18, 2) NULL,     -- Thêm mới: Giảm trừ người phụ thuộc
        [TaxableIncome]              DECIMAL(18, 2) NULL,     -- Thêm mới: Thu nhập tính thuế TNCN
        [PIT]                        DECIMAL(18, 2) NULL,     -- Sửa từ real -> decimal(18,2) (Thuế TNCN 7 bậc)
        [OtherDeduction]             DECIMAL(18, 2) NULL,     -- Thêm mới: Khấu trừ khác (tạm ứng, phạt...)
        [NetSalary]                  DECIMAL(18, 2) NULL,     -- Thêm mới: Lương thực lĩnh
        [PayrollStatus]              VARCHAR(20)    NOT NULL CONSTRAINT [DF_Pay_Status] DEFAULT ('Draft'),
        [Date]                       DATE           NULL,
        [CreateTime]                 DATETIME       NOT NULL CONSTRAINT [DF_Pay_CreateTime] DEFAULT (GETDATE()),
        [UpdateBy]                   VARCHAR(12)    NULL,
        [IsDeleted]                  BIT            NULL CONSTRAINT [DF_Pay_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_Pay] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_Pay_EmployeeInformation] FOREIGN KEY ([IdEmployee]) REFERENCES [dbo].[EmployeeInformation] ([Id]),
        CONSTRAINT [FK_Pay_PayrollPeriod]       FOREIGN KEY ([PeriodId])   REFERENCES [dbo].[PayrollPeriod] ([PeriodId]),
        CONSTRAINT [CK_Pay_Status] CHECK ([PayrollStatus] IN ('Draft', 'Calculated', 'Approved', 'Paid'))
    );
END
GO

-- Thêm mới: Bảng [PayrollDetail] lưu diễn giải chi tiết từng dòng thu nhập/khấu trừ để xuất phiếu lương (Payslip).
IF OBJECT_ID(N'[dbo].[PayrollDetail]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[PayrollDetail] (
        [DetailId]    BIGINT         IDENTITY(1,1) NOT NULL,
        [PayId]       VARCHAR(20)    NOT NULL,
        [ItemType]    VARCHAR(20)    NOT NULL, -- Earning (Thu nhập), Deduction (Khấu trừ), EmployerCost (Chi phí DN)
        [ItemCode]    VARCHAR(30)    NOT NULL,
        [ItemName]    NVARCHAR(150)  NOT NULL,
        [Amount]      DECIMAL(18, 2) NOT NULL,
        [Note]        NVARCHAR(300)  NULL,
        CONSTRAINT [PK_PayrollDetail] PRIMARY KEY CLUSTERED ([DetailId] ASC),
        CONSTRAINT [FK_PayrollDetail_Pay] FOREIGN KEY ([PayId]) REFERENCES [dbo].[Pay] ([Id]),
        CONSTRAINT [CK_PayrollDetail_Type] CHECK ([ItemType] IN ('Earning', 'Deduction', 'EmployerCost'))
    );
END
GO

-- Thêm mới: Stored Procedure [sp_CalculateEmployeeKpiFromTasks] tính KPI tạm thời theo To-do Task
-- cho một nhân viên (hoặc toàn bộ nhân viên đang làm việc) trong kỳ @PeriodId.
CREATE OR ALTER PROCEDURE [dbo].[sp_CalculateEmployeeKpiFromTasks]
    @PeriodId     VARCHAR(10),
    @IdEmployee   VARCHAR(12) = NULL,
    @CalculatedBy VARCHAR(12) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @FromDate DATE, @ToDate DATE;
    SELECT @FromDate = [FromDate], @ToDate = [ToDate]
    FROM [dbo].[PayrollPeriod]
    WHERE [PeriodId] = @PeriodId;

    IF @FromDate IS NULL
    BEGIN
        RAISERROR(N'Không tìm thấy kỳ lương [%s] trong bảng PayrollPeriod.', 16, 1, @PeriodId);
        RETURN;
    END

    ;WITH TaskAgg AS (
        SELECT
            e.[Id] AS [IdEmployee],
            COUNT(t.[TaskId]) AS [TotalTasks],
            SUM(CASE WHEN t.[Status] = 'Completed' THEN 1 ELSE 0 END) AS [CompletedTasks],
            SUM(CASE WHEN t.[Status] = 'Completed' AND (t.[DueDate] IS NULL OR t.[CompletedAt] <= t.[DueDate]) THEN 1 ELSE 0 END) AS [OnTimeTasks],
            ISNULL(SUM(CASE WHEN t.[Status] = 'Completed' AND t.[Score10] IS NOT NULL THEN t.[Weight] ELSE 0 END), 0) AS [TotalWeight],
            CASE
                WHEN ISNULL(SUM(CASE WHEN t.[Status] = 'Completed' AND t.[Score10] IS NOT NULL THEN t.[Weight] ELSE 0 END), 0) > 0
                THEN CAST(ROUND(
                    SUM(CASE WHEN t.[Status] = 'Completed' AND t.[Score10] IS NOT NULL THEN t.[Score10] * t.[Weight] ELSE 0 END)
                    / SUM(CASE WHEN t.[Status] = 'Completed' AND t.[Score10] IS NOT NULL THEN t.[Weight] ELSE 0 END)
                , 2) AS DECIMAL(4, 2))
                ELSE CAST(0.00 AS DECIMAL(4, 2))
            END AS [KpiScore10],
            ISNULL(c.[KpiBonusBase], 0) AS [KpiBonusBase]
        FROM [dbo].[EmployeeInformation] e
        LEFT JOIN [dbo].[TodoTask] t
            ON t.[AssignedToEmployeeId] = e.[Id]
           AND t.[IsDeleted] = 0
           AND (
                (t.[CompletedAt] IS NOT NULL AND CAST(t.[CompletedAt] AS DATE) BETWEEN @FromDate AND @ToDate)
                OR (t.[DueDate] IS NOT NULL AND CAST(t.[DueDate] AS DATE) BETWEEN @FromDate AND @ToDate)
           )
        OUTER APPLY (
            SELECT TOP 1 ec.[KpiBonusBase]
            FROM [dbo].[EmployeeContract] ec
            WHERE ec.[IdEmployee] = e.[Id]
              AND ec.[IsActive] = 1
              AND ec.[EffectiveFrom] <= @ToDate
              AND (ec.[EffectiveTo] IS NULL OR ec.[EffectiveTo] >= @FromDate)
            ORDER BY ec.[EffectiveFrom] DESC
        ) c
        WHERE e.[IsDeleted] = 0
          AND e.[EmploymentStatus] IN ('Probation', 'Active')
          AND (@IdEmployee IS NULL OR e.[Id] = @IdEmployee)
        GROUP BY e.[Id], c.[KpiBonusBase]
    ),
    Scored AS (
        SELECT
            ta.*,
            CASE
                WHEN ta.[KpiScore10] >= 9.00 THEN 'A+'
                WHEN ta.[KpiScore10] >= 8.00 THEN 'A'
                WHEN ta.[KpiScore10] >= 6.50 THEN 'B'
                WHEN ta.[KpiScore10] >= 5.00 THEN 'C'
                ELSE 'D'
            END AS [KpiGrade],
            CASE
                WHEN ta.[KpiScore10] >= 9.00 THEN CAST(1.2000 AS DECIMAL(5, 4)) -- Xuất sắc: 120% quỹ thưởng KPI
                WHEN ta.[KpiScore10] >= 8.00 THEN CAST(1.0000 AS DECIMAL(5, 4)) -- Tốt: 100%
                WHEN ta.[KpiScore10] >= 6.50 THEN CAST(0.8000 AS DECIMAL(5, 4)) -- Khá: 80%
                WHEN ta.[KpiScore10] >= 5.00 THEN CAST(0.5000 AS DECIMAL(5, 4)) -- Trung bình: 50%
                ELSE CAST(0.0000 AS DECIMAL(5, 4))                              -- Chưa đạt: 0%
            END AS [KpiBonusRate]
        FROM TaskAgg ta
    )
    MERGE [dbo].[EmployeeKpiSummary] AS tgt
    USING Scored AS src
    ON tgt.[PeriodId] = @PeriodId AND tgt.[IdEmployee] = src.[IdEmployee]
    WHEN MATCHED THEN
        UPDATE SET
            tgt.[TotalTasks]     = src.[TotalTasks],
            tgt.[CompletedTasks] = src.[CompletedTasks],
            tgt.[OnTimeTasks]    = src.[OnTimeTasks],
            tgt.[TotalWeight]    = src.[TotalWeight],
            tgt.[KpiScore10]     = src.[KpiScore10],
            tgt.[KpiGrade]       = src.[KpiGrade],
            tgt.[KpiBonusRate]   = src.[KpiBonusRate],
            tgt.[KpiBonusAmount] = ROUND(src.[KpiBonusBase] * src.[KpiBonusRate], 0),
            tgt.[CalculatedAt]   = GETDATE(),
            tgt.[CalculatedBy]   = @CalculatedBy
    WHEN NOT MATCHED BY TARGET THEN
        INSERT ([PeriodId], [IdEmployee], [TotalTasks], [CompletedTasks], [OnTimeTasks], [TotalWeight],
                [KpiScore10], [KpiGrade], [KpiBonusRate], [KpiBonusAmount], [CalculatedBy])
        VALUES (@PeriodId, src.[IdEmployee], src.[TotalTasks], src.[CompletedTasks], src.[OnTimeTasks], src.[TotalWeight],
                src.[KpiScore10], src.[KpiGrade], src.[KpiBonusRate], ROUND(src.[KpiBonusBase] * src.[KpiBonusRate], 0), @CalculatedBy);

    SELECT * FROM [dbo].[EmployeeKpiSummary]
    WHERE [PeriodId] = @PeriodId
      AND (@IdEmployee IS NULL OR [IdEmployee] = @IdEmployee);
END
GO

-- Thêm mới: Stored Procedure [sp_CalculateVnPayroll] tính lương chuẩn Việt Nam theo kỳ @PeriodId:
--   - Lương theo ngày công + OT (150%/200%/300%) + Phụ cấp ca đêm (+30%) + Phụ cấp + Thưởng KPI
--   - Trừ BHXH (8%), BHYT (1.5%), BHTN (1%) có áp trần theo lương cơ sở & lương tối thiểu vùng
--   - Tính giảm trừ bản thân & người phụ thuộc -> Thu nhập tính thuế -> Thuế TNCN 7 bậc lũy tiến -> NetSalary.
CREATE OR ALTER PROCEDURE [dbo].[sp_CalculateVnPayroll]
    @PeriodId     VARCHAR(10),
    @IdEmployee   VARCHAR(12) = NULL,
    @CalculatedBy VARCHAR(12) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @FromDate DATE, @ToDate DATE, @StdDays DECIMAL(4, 2);
    SELECT @FromDate = [FromDate], @ToDate = [ToDate], @StdDays = [StandardWorkDays]
    FROM [dbo].[PayrollPeriod]
    WHERE [PeriodId] = @PeriodId;

    IF @FromDate IS NULL
    BEGIN
        RAISERROR(N'Không tìm thấy kỳ lương [%s] trong bảng PayrollPeriod.', 16, 1, @PeriodId);
        RETURN;
    END

    -- Lấy bộ cấu hình luật lương/BH/thuế VN đang có hiệu lực cho kỳ lương
    DECLARE @ConfigId INT, @BaseRef DECIMAL(18,2), @CapFactor INT, @Reg1Min DECIMAL(18,2),
            @PersonalDed DECIMAL(18,2), @DependentDed DECIMAL(18,2),
            @EmpSI DECIMAL(5,4), @EmpHI DECIMAL(5,4), @EmpUI DECIMAL(5,4),
            @ErSI  DECIMAL(5,4), @ErHI  DECIMAL(5,4), @ErUI  DECIMAL(5,4),
            @OtWk DECIMAL(4,2), @OtWe DECIMAL(4,2), @OtHo DECIMAL(4,2), @NightExtra DECIMAL(4,2), @StdHours DECIMAL(4,2);

    SELECT TOP 1
        @ConfigId     = [ConfigId],
        @BaseRef      = [BaseReferenceSalary],
        @CapFactor    = [SocialHealthCapFactor],
        @Reg1Min      = [Region1MinWage],
        @PersonalDed  = [PersonalDeduction],
        @DependentDed = [DependentDeduction],
        @EmpSI        = [EmpSocialInsRate],
        @EmpHI        = [EmpHealthInsRate],
        @EmpUI        = [EmpUnempInsRate],
        @ErSI         = [ErSocialInsRate],
        @ErHI         = [ErHealthInsRate],
        @ErUI         = [ErUnempInsRate],
        @OtWk         = [OtWeekdayMultiplier],
        @OtWe         = [OtWeekendMultiplier],
        @OtHo         = [OtHolidayMultiplier],
        @NightExtra   = [NightShiftExtraRate],
        @StdHours     = [StandardHoursPerDay]
    FROM [dbo].[VnPayrollConfig]
    WHERE [IsActive] = 1
      AND [EffectiveFrom] <= @ToDate
      AND ([EffectiveTo] IS NULL OR [EffectiveTo] >= @FromDate)
    ORDER BY [EffectiveFrom] DESC;

    IF @ConfigId IS NULL
    BEGIN
        RAISERROR(N'Chưa có cấu hình VnPayrollConfig hiệu lực cho kỳ [%s].', 16, 1, @PeriodId);
        RETURN;
    END

    DECLARE @SiHiCap DECIMAL(18, 2) = @BaseRef * @CapFactor; -- Trần đóng BHXH & BHYT = 20 * Lương cơ sở
    DECLARE @UiCap   DECIMAL(18, 2) = @Reg1Min * @CapFactor; -- Trần đóng BHTN = 20 * Lương tối thiểu vùng

    ;WITH EmpBase AS (
        SELECT
            e.[Id] AS [IdEmployee],
            e.[DependentCount],
            ISNULL(c.[BaseSalary], 0) AS [BaseSalary],
            ISNULL(c.[InsuranceSalary], 0) AS [ContractInsSalary],
            ISNULL(ts.[TotalWorkDay], ISNULL(al.[SumWorkDay], @StdDays)) AS [TotalWorkDay],
            ISNULL(ts.[OvertimeWeekdayHours], ISNULL(al.[OtWkHours], 0)) AS [OtWkHours],
            ISNULL(ts.[OvertimeWeekendHours], ISNULL(al.[OtWeHours], 0)) AS [OtWeHours],
            ISNULL(ts.[OvertimeHolidayHours], ISNULL(al.[OtHoHours], 0)) AS [OtHoHours],
            ISNULL(ts.[NightShiftHours],      ISNULL(al.[NightHours], 0)) AS [NightHours],
            ISNULL(aw.[TaxableAllow], 0)    AS [TaxableAllow],
            ISNULL(aw.[NonTaxableAllow], 0) AS [NonTaxableAllow],
            ISNULL(kpi.[KpiBonusAmount], 0) AS [KpiBonus]
        FROM [dbo].[EmployeeInformation] e
        OUTER APPLY (
            SELECT TOP 1 ec.[BaseSalary], ec.[InsuranceSalary]
            FROM [dbo].[EmployeeContract] ec
            WHERE ec.[IdEmployee] = e.[Id]
              AND ec.[IsActive] = 1
              AND ec.[EffectiveFrom] <= @ToDate
              AND (ec.[EffectiveTo] IS NULL OR ec.[EffectiveTo] >= @FromDate)
            ORDER BY ec.[EffectiveFrom] DESC
        ) c
        OUTER APPLY (
            SELECT TOP 1 t.[TotalWorkDay], t.[OvertimeWeekdayHours], t.[OvertimeWeekendHours], t.[OvertimeHolidayHours], t.[NightShiftHours]
            FROM [dbo].[Timesheet] t
            WHERE t.[IdEmployee] = e.[Id]
              AND ISNULL(t.[IsDeleted], 0) = 0
              AND t.[Date] BETWEEN @FromDate AND @ToDate
            ORDER BY t.[Date] DESC
        ) ts
        OUTER APPLY (
            SELECT
                SUM(a.[WorkDayEarned]) AS [SumWorkDay],
                SUM(CASE WHEN a.[OvertimeType] = 'Weekday' THEN a.[OvertimeHours] ELSE 0 END) AS [OtWkHours],
                SUM(CASE WHEN a.[OvertimeType] = 'Weekend' THEN a.[OvertimeHours] ELSE 0 END) AS [OtWeHours],
                SUM(CASE WHEN a.[OvertimeType] = 'Holiday' THEN a.[OvertimeHours] ELSE 0 END) AS [OtHoHours],
                SUM(a.[NightHours]) AS [NightHours]
            FROM [dbo].[AttendanceLog] a
            WHERE a.[IdEmployee] = e.[Id]
              AND a.[WorkDate] BETWEEN @FromDate AND @ToDate
        ) al
        OUTER APPLY (
            SELECT
                SUM(CASE WHEN ea.[IsTaxable] = 1 THEN ea.[Amount] ELSE 0 END) AS [TaxableAllow],
                SUM(CASE WHEN ea.[IsTaxable] = 0 THEN ea.[Amount] ELSE 0 END) AS [NonTaxableAllow]
            FROM [dbo].[EmployeeAllowance] ea
            WHERE ea.[IdEmployee] = e.[Id]
              AND ea.[IsDeleted] = 0
              AND ea.[EffectiveFrom] <= @ToDate
              AND (ea.[EffectiveTo] IS NULL OR ea.[EffectiveTo] >= @FromDate)
        ) aw
        LEFT JOIN [dbo].[EmployeeKpiSummary] kpi
            ON kpi.[PeriodId] = @PeriodId AND kpi.[IdEmployee] = e.[Id]
        WHERE e.[IsDeleted] = 0
          AND e.[EmploymentStatus] IN ('Probation', 'Active')
          AND (@IdEmployee IS NULL OR e.[Id] = @IdEmployee)
    ),
    Calc1 AS (
        SELECT
            eb.*,
            CASE WHEN @StdDays > 0 THEN ROUND(eb.[BaseSalary] * eb.[TotalWorkDay] / @StdDays, 0) ELSE 0 END AS [ActualBasePay],
            CASE WHEN @StdDays > 0 AND @StdHours > 0
                 THEN ROUND((eb.[BaseSalary] / (@StdDays * @StdHours)) * (
                        eb.[OtWkHours] * @OtWk + eb.[OtWeHours] * @OtWe + eb.[OtHoHours] * @OtHo + eb.[NightHours] * @NightExtra
                      ), 0)
                 ELSE 0 END AS [OvertimePay],
            CASE WHEN eb.[ContractInsSalary] > @SiHiCap THEN @SiHiCap ELSE eb.[ContractInsSalary] END AS [SiHiBase],
            CASE WHEN eb.[ContractInsSalary] > @UiCap   THEN @UiCap   ELSE eb.[ContractInsSalary] END AS [UiBase]
        FROM EmpBase eb
    ),
    Calc2 AS (
        SELECT
            c1.*,
            (c1.[ActualBasePay] + c1.[OvertimePay] + c1.[TaxableAllow] + c1.[NonTaxableAllow] + c1.[KpiBonus]) AS [GrossSalary],
            ROUND(c1.[SiHiBase] * @EmpSI, 0) AS [EmpSocialIns],
            ROUND(c1.[SiHiBase] * @EmpHI, 0) AS [EmpHealthIns],
            ROUND(c1.[UiBase]   * @EmpUI, 0) AS [EmpUnempIns],
            ROUND(c1.[SiHiBase] * @ErSI,  0) AS [ErSocialIns],
            ROUND(c1.[SiHiBase] * @ErHI,  0) AS [ErHealthIns],
            ROUND(c1.[UiBase]   * @ErUI,  0) AS [ErUnempIns],
            @PersonalDed AS [PersonalDedAmt],
            (@DependentDed * c1.[DependentCount]) AS [DependentDedAmt]
        FROM Calc1 c1
    ),
    Calc3 AS (
        SELECT
            c2.*,
            -- Thu nhập tính thuế = Gross - Phụ cấp miễn thuế - Phần chênh lệch OT miễn thuế (tạm tính phần trên 100%) - BH bắt buộc - Giảm trừ gia cảnh
            CASE
                WHEN (c2.[ActualBasePay] + c2.[TaxableAllow] + c2.[KpiBonus]
                      - (c2.[EmpSocialIns] + c2.[EmpHealthIns] + c2.[EmpUnempIns])
                      - c2.[PersonalDedAmt] - c2.[DependentDedAmt]) > 0
                THEN (c2.[ActualBasePay] + c2.[TaxableAllow] + c2.[KpiBonus]
                      - (c2.[EmpSocialIns] + c2.[EmpHealthIns] + c2.[EmpUnempIns])
                      - c2.[PersonalDedAmt] - c2.[DependentDedAmt])
                ELSE CAST(0 AS DECIMAL(18, 2))
            END AS [TaxableIncome]
        FROM Calc2 c2
    ),
    CalcFinal AS (
        SELECT
            c3.*,
            ISNULL(ROUND(c3.[TaxableIncome] * tb.[TaxRate] - tb.[QuickDeduction], 0), 0) AS [PIT]
        FROM Calc3 c3
        OUTER APPLY (
            SELECT TOP 1 b.[TaxRate], b.[QuickDeduction]
            FROM [dbo].[VnPitTaxBracket] b
            WHERE b.[ConfigId] = @ConfigId
              AND c3.[TaxableIncome] > b.[FromAmount]
              AND (b.[ToAmount] IS NULL OR c3.[TaxableIncome] <= b.[ToAmount])
            ORDER BY b.[BracketNo] ASC
        ) tb
    )
    MERGE [dbo].[Pay] AS tgt
    USING (
        SELECT
            LEFT(REPLACE(@PeriodId, '-', '') + '_' + [IdEmployee], 20) AS [PayId],
            *
        FROM CalcFinal
    ) AS src
    ON tgt.[Id] = src.[PayId]
    WHEN MATCHED THEN
        UPDATE SET
            tgt.[PeriodId]                = @PeriodId,
            tgt.[BaseSalary]              = src.[BaseSalary],
            tgt.[InsuranceSalary]         = src.[SiHiBase],
            tgt.[TotalWorkDay]            = src.[TotalWorkDay],
            tgt.[ActualBasePay]           = src.[ActualBasePay],
            tgt.[OvertimePay]             = src.[OvertimePay],
            tgt.[Allowance]               = src.[TaxableAllow],
            tgt.[NonTaxableAllowance]     = src.[NonTaxableAllow],
            tgt.[KpiBonus]                = src.[KpiBonus],
            tgt.[GrossSalary]             = src.[GrossSalary],
            tgt.[SocialInsurance]         = src.[EmpSocialIns],
            tgt.[HealthInsurance]         = src.[EmpHealthIns],
            tgt.[UnemploymentInsurance]   = src.[EmpUnempIns],
            tgt.[EmployerSocialInsurance] = src.[ErSocialIns],
            tgt.[EmployerHealthInsurance] = src.[ErHealthIns],
            tgt.[EmployerUnemploymentIns] = src.[ErUnempIns],
            tgt.[PersonalDeduction]       = src.[PersonalDedAmt],
            tgt.[DependentDeduction]      = src.[DependentDedAmt],
            tgt.[TaxableIncome]           = src.[TaxableIncome],
            tgt.[PIT]                     = src.[PIT],
            tgt.[NetSalary]               = src.[GrossSalary] - src.[EmpSocialIns] - src.[EmpHealthIns] - src.[EmpUnempIns] - src.[PIT],
            tgt.[PayrollStatus]           = 'Calculated',
            tgt.[Date]                    = @ToDate,
            tgt.[UpdateBy]                = @CalculatedBy
    WHEN NOT MATCHED BY TARGET THEN
        INSERT (
            [Id], [PeriodId], [IdEmployee], [BaseSalary], [InsuranceSalary], [TotalWorkDay],
            [ActualBasePay], [OvertimePay], [Allowance], [NonTaxableAllowance], [Bonus], [KpiBonus],
            [GrossSalary], [SocialInsurance], [HealthInsurance], [UnemploymentInsurance],
            [EmployerSocialInsurance], [EmployerHealthInsurance], [EmployerUnemploymentIns],
            [PersonalDeduction], [DependentDeduction], [TaxableIncome], [PIT], [OtherDeduction],
            [NetSalary], [PayrollStatus], [Date], [UpdateBy], [IsDeleted]
        )
        VALUES (
            src.[PayId], @PeriodId, src.[IdEmployee], src.[BaseSalary], src.[SiHiBase], src.[TotalWorkDay],
            src.[ActualBasePay], src.[OvertimePay], src.[TaxableAllow], src.[NonTaxableAllow], 0, src.[KpiBonus],
            src.[GrossSalary], src.[EmpSocialIns], src.[EmpHealthIns], src.[EmpUnempIns],
            src.[ErSocialIns], src.[ErHealthIns], src.[ErUnempIns],
            src.[PersonalDedAmt], src.[DependentDedAmt], src.[TaxableIncome], src.[PIT], 0,
            src.[GrossSalary] - src.[EmpSocialIns] - src.[EmpHealthIns] - src.[EmpUnempIns] - src.[PIT],
            'Calculated', @ToDate, @CalculatedBy, 0
        );

    UPDATE [dbo].[PayrollPeriod]
    SET [Status] = 'Calculated'
    WHERE [PeriodId] = @PeriodId AND [Status] = 'Draft';

    SELECT * FROM [dbo].[Pay]
    WHERE [PeriodId] = @PeriodId
      AND (@IdEmployee IS NULL OR [IdEmployee] = @IdEmployee);
END
GO

-- ============================================================================
-- PHẦN 5: DỮ LIỆU KHỞI TẠO MẪU (SEED DATA) CHUẨN VIỆT NAM
-- Lý do thêm mới: Tạo sẵn danh mục loại ca, ca làm việc mẫu, loại bảo hiểm,
-- loại nghỉ phép, ngày lễ VN và bộ thông số lương + 7 bậc thuế TNCN Việt Nam.
-- ============================================================================

-- 5.0. Thêm mới: Danh mục hành chính Việt Nam (63 tỉnh/thành theo mã chính thức 01..96) và dữ liệu mẫu
-- Quận/Huyện, Phường/Xã của Hà Nội, Đà Nẵng, TP. Hồ Chí Minh để kiểm thử ngay [EmployeeAddress] / [vw_EmployeeAddressDetail].
-- Dùng MERGE theo [Code] để chạy lại không bị trùng; danh sách Quận/Huyện, Phường/Xã đầy đủ có thể import bổ sung sau.
MERGE [dbo].[VnProvince] AS tgt
USING (VALUES
    ('01', N'Hà Nội', N'Thành phố Trung ương'),
    ('02', N'Hà Giang', N'Tỉnh'),
    ('04', N'Cao Bằng', N'Tỉnh'),
    ('06', N'Bắc Kạn', N'Tỉnh'),
    ('08', N'Tuyên Quang', N'Tỉnh'),
    ('10', N'Lào Cai', N'Tỉnh'),
    ('11', N'Điện Biên', N'Tỉnh'),
    ('12', N'Lai Châu', N'Tỉnh'),
    ('14', N'Sơn La', N'Tỉnh'),
    ('15', N'Yên Bái', N'Tỉnh'),
    ('17', N'Hòa Bình', N'Tỉnh'),
    ('19', N'Thái Nguyên', N'Tỉnh'),
    ('20', N'Lạng Sơn', N'Tỉnh'),
    ('22', N'Quảng Ninh', N'Tỉnh'),
    ('24', N'Bắc Giang', N'Tỉnh'),
    ('25', N'Phú Thọ', N'Tỉnh'),
    ('26', N'Vĩnh Phúc', N'Tỉnh'),
    ('27', N'Bắc Ninh', N'Tỉnh'),
    ('30', N'Hải Dương', N'Tỉnh'),
    ('31', N'Hải Phòng', N'Thành phố Trung ương'),
    ('33', N'Hưng Yên', N'Tỉnh'),
    ('34', N'Thái Bình', N'Tỉnh'),
    ('35', N'Hà Nam', N'Tỉnh'),
    ('36', N'Nam Định', N'Tỉnh'),
    ('37', N'Ninh Bình', N'Tỉnh'),
    ('38', N'Thanh Hóa', N'Tỉnh'),
    ('40', N'Nghệ An', N'Tỉnh'),
    ('42', N'Hà Tĩnh', N'Tỉnh'),
    ('44', N'Quảng Bình', N'Tỉnh'),
    ('45', N'Quảng Trị', N'Tỉnh'),
    ('46', N'Thừa Thiên Huế', N'Tỉnh'),
    ('48', N'Đà Nẵng', N'Thành phố Trung ương'),
    ('49', N'Quảng Nam', N'Tỉnh'),
    ('51', N'Quảng Ngãi', N'Tỉnh'),
    ('52', N'Bình Định', N'Tỉnh'),
    ('54', N'Phú Yên', N'Tỉnh'),
    ('56', N'Khánh Hòa', N'Tỉnh'),
    ('58', N'Ninh Thuận', N'Tỉnh'),
    ('60', N'Bình Thuận', N'Tỉnh'),
    ('62', N'Kon Tum', N'Tỉnh'),
    ('64', N'Gia Lai', N'Tỉnh'),
    ('66', N'Đắk Lắk', N'Tỉnh'),
    ('67', N'Đắk Nông', N'Tỉnh'),
    ('68', N'Lâm Đồng', N'Tỉnh'),
    ('70', N'Bình Phước', N'Tỉnh'),
    ('72', N'Tây Ninh', N'Tỉnh'),
    ('74', N'Bình Dương', N'Tỉnh'),
    ('75', N'Đồng Nai', N'Tỉnh'),
    ('77', N'Bà Rịa - Vũng Tàu', N'Tỉnh'),
    ('79', N'Hồ Chí Minh', N'Thành phố Trung ương'),
    ('80', N'Long An', N'Tỉnh'),
    ('82', N'Tiền Giang', N'Tỉnh'),
    ('83', N'Bến Tre', N'Tỉnh'),
    ('84', N'Trà Vinh', N'Tỉnh'),
    ('86', N'Vĩnh Long', N'Tỉnh'),
    ('87', N'Đồng Tháp', N'Tỉnh'),
    ('89', N'An Giang', N'Tỉnh'),
    ('91', N'Kiên Giang', N'Tỉnh'),
    ('92', N'Cần Thơ', N'Thành phố Trung ương'),
    ('93', N'Hậu Giang', N'Tỉnh'),
    ('94', N'Sóc Trăng', N'Tỉnh'),
    ('95', N'Bạc Liêu', N'Tỉnh'),
    ('96', N'Cà Mau', N'Tỉnh')
) AS src ([Code], [Name], [AdministrativeType])
ON tgt.[Code] = src.[Code]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([Code], [Name], [AdministrativeType]) VALUES (src.[Code], src.[Name], src.[AdministrativeType]);
GO

MERGE [dbo].[VnDistrict] AS tgt
USING (
    SELECT d.[Code], p.[Id] AS [ProvinceId], d.[Name]
    FROM (VALUES
    ('001', '01', N'Quận Ba Đình'),
    ('002', '01', N'Quận Hoàn Kiếm'),
    ('003', '01', N'Quận Tây Hồ'),
    ('004', '01', N'Quận Long Biên'),
    ('005', '01', N'Quận Cầu Giấy'),
    ('006', '01', N'Quận Đống Đa'),
    ('007', '01', N'Quận Hai Bà Trưng'),
    ('008', '01', N'Quận Hoàng Mai'),
    ('009', '01', N'Quận Thanh Xuân'),
    ('490', '48', N'Quận Liên Chiểu'),
    ('491', '48', N'Quận Thanh Khê'),
    ('492', '48', N'Quận Hải Châu'),
    ('493', '48', N'Quận Sơn Trà'),
    ('494', '48', N'Quận Ngũ Hành Sơn'),
    ('495', '48', N'Quận Cẩm Lệ'),
    ('760', '79', N'Quận 1'),
    ('761', '79', N'Quận 12'),
    ('764', '79', N'Quận Gò Vấp'),
    ('765', '79', N'Quận Bình Thạnh'),
    ('766', '79', N'Quận Tân Bình'),
    ('767', '79', N'Quận Tân Phú'),
    ('768', '79', N'Quận Phú Nhuận'),
    ('769', '79', N'Thành phố Thủ Đức'),
    ('770', '79', N'Quận 3'),
    ('771', '79', N'Quận 10'),
    ('773', '79', N'Quận 4'),
    ('774', '79', N'Quận 5'),
    ('778', '79', N'Quận 7')
    ) AS d ([Code], [ProvinceCode], [Name])
    INNER JOIN [dbo].[VnProvince] p ON p.[Code] = d.[ProvinceCode]
) AS src
ON tgt.[Code] = src.[Code]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([ProvinceId], [Code], [Name]) VALUES (src.[ProvinceId], src.[Code], src.[Name]);
GO

MERGE [dbo].[VnWard] AS tgt
USING (
    SELECT w.[Code], d.[Id] AS [DistrictId], w.[Name]
    FROM (VALUES
    ('00001', '001', N'Phường Phúc Xá'),
    ('00004', '001', N'Phường Trúc Bạch'),
    ('00006', '001', N'Phường Vĩnh Phúc'),
    ('00007', '001', N'Phường Cống Vị'),
    ('00008', '001', N'Phường Liễu Giai'),
    ('00010', '001', N'Phường Nguyễn Trung Trực'),
    ('00013', '001', N'Phường Quán Thánh'),
    ('00016', '001', N'Phường Ngọc Hà'),
    ('00019', '001', N'Phường Điện Biên'),
    ('00022', '001', N'Phường Đội Cấn'),
    ('00025', '001', N'Phường Ngọc Khánh'),
    ('00028', '001', N'Phường Kim Mã'),
    ('00031', '001', N'Phường Giảng Võ'),
    ('00034', '001', N'Phường Thành Công'),
    ('00037', '002', N'Phường Phúc Tân'),
    ('00040', '002', N'Phường Đồng Xuân'),
    ('00043', '002', N'Phường Hàng Mã'),
    ('00046', '002', N'Phường Hàng Buồm'),
    ('00049', '002', N'Phường Hàng Đào'),
    ('00052', '002', N'Phường Hàng Bồ'),
    ('00055', '002', N'Phường Cửa Đông'),
    ('00058', '002', N'Phường Lý Thái Tổ'),
    ('00061', '002', N'Phường Hàng Bạc'),
    ('00064', '002', N'Phường Hàng Gai'),
    ('00067', '002', N'Phường Chương Dương'),
    ('00070', '002', N'Phường Hàng Trống'),
    ('00073', '002', N'Phường Cửa Nam'),
    ('00076', '002', N'Phường Hàng Bông'),
    ('00079', '002', N'Phường Tràng Tiền'),
    ('00082', '002', N'Phường Trần Hưng Đạo'),
    ('00085', '002', N'Phường Phan Chu Trinh'),
    ('00088', '002', N'Phường Hàng Bài'),
    ('00157', '005', N'Phường Nghĩa Đô'),
    ('00160', '005', N'Phường Nghĩa Tân'),
    ('00163', '005', N'Phường Mai Dịch'),
    ('00166', '005', N'Phường Dịch Vọng'),
    ('00167', '005', N'Phường Dịch Vọng Hậu'),
    ('00169', '005', N'Phường Quan Hoa'),
    ('00172', '005', N'Phường Yên Hòa'),
    ('00175', '005', N'Phường Trung Hòa'),
    ('20194', '490', N'Phường Hòa Hiệp Bắc'),
    ('20195', '490', N'Phường Hòa Hiệp Nam'),
    ('20197', '490', N'Phường Hòa Khánh Bắc'),
    ('20198', '490', N'Phường Hòa Khánh Nam'),
    ('20200', '490', N'Phường Hòa Minh'),
    ('20209', '492', N'Phường Thanh Bình'),
    ('20210', '492', N'Phường Thuận Phước'),
    ('20212', '492', N'Phường Thạch Thang'),
    ('20213', '492', N'Phường Hải Châu I'),
    ('20215', '492', N'Phường Hải Châu II'),
    ('20218', '492', N'Phường Phước Ninh'),
    ('20224', '492', N'Phường Bình Hiên'),
    ('20233', '492', N'Phường Hòa Thuận Tây'),
    ('26734', '760', N'Phường Tân Định'),
    ('26737', '760', N'Phường Đa Kao'),
    ('26740', '760', N'Phường Bến Nghé'),
    ('26743', '760', N'Phường Bến Thành'),
    ('26746', '760', N'Phường Nguyễn Thái Bình'),
    ('26749', '760', N'Phường Phạm Ngũ Lão'),
    ('26752', '760', N'Phường Cầu Ông Lãnh'),
    ('26755', '760', N'Phường Cô Giang'),
    ('26758', '760', N'Phường Nguyễn Cư Trinh'),
    ('26761', '760', N'Phường Cầu Kho'),
    ('26764', '770', N'Phường Võ Thị Sáu'),
    ('26767', '770', N'Phường 12'),
    ('26770', '770', N'Phường 14')
    ) AS w ([Code], [DistrictCode], [Name])
    INNER JOIN [dbo].[VnDistrict] d ON d.[Code] = w.[DistrictCode]
) AS src
ON tgt.[Code] = src.[Code]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([DistrictId], [Code], [Name]) VALUES (src.[DistrictId], src.[Code], src.[Name]);
GO

-- 5.1. Loại ca & Ca làm việc mẫu
-- Chỉnh sửa theo góp ý của người dùng: bổ sung loại ca Part-time (ST_PT), đổi giờ ca hành chính thành 08:00 - 17:00,
-- và thêm các ca Part-time / Ca gãy. Giờ nghỉ trưa không còn lưu ở [BreakStartTime]/[BreakEndTime] (đã bỏ khỏi [WorkShift])
-- mà thể hiện bằng khoảng trống giữa 2 khung giờ trong [WorkShiftSegment].
MERGE [dbo].[ShiftType] AS tgt
USING (VALUES
    ('ST_HC',  N'Ca hành chính', N'Làm việc giờ hành chính ban ngày'),
    ('ST_S',   N'Ca sáng',       N'Ca sản xuất / vận hành buổi sáng'),
    ('ST_C',   N'Ca chiều',      N'Ca sản xuất / vận hành buổi chiều'),
    ('ST_D',   N'Ca đêm',        N'Ca làm việc ban đêm (22:00 - 06:00, hưởng +30%)'),
    ('ST_GAY', N'Ca gãy',        N'Ca chia làm 2 khung giờ tách rời trong ngày'),
    ('ST_PT',  N'Ca bán thời gian (Part-time)', N'Ca làm việc dưới số giờ chuẩn, tính công theo tỷ lệ')
) AS src ([ShiftTypeId], [DisplayName], [Description])
ON tgt.[ShiftTypeId] = src.[ShiftTypeId]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([ShiftTypeId], [DisplayName], [Description]) VALUES (src.[ShiftTypeId], src.[DisplayName], src.[Description]);
GO

MERGE [dbo].[WorkShift] AS tgt
USING (VALUES
    ('SHF_HC',   'ST_HC',  'HC-01',  N'Hành chính 08:00 - 17:00',                 CAST('08:00:00' AS TIME), CAST('17:00:00' AS TIME), 8.00, 1.00, 10, 5, 0, 0.0000),
    ('SHF_S1',   'ST_S',   'CA-S1',  N'Ca sáng 06:00 - 14:00',                    CAST('06:00:00' AS TIME), CAST('14:00:00' AS TIME), 8.00, 1.00, 10, 5, 0, 0.0000),
    ('SHF_C1',   'ST_C',   'CA-C1',  N'Ca chiều 14:00 - 22:00',                   CAST('14:00:00' AS TIME), CAST('22:00:00' AS TIME), 8.00, 1.00, 10, 5, 0, 0.0000),
    ('SHF_D1',   'ST_D',   'CA-D1',  N'Ca đêm 22:00 - 06:00',                     CAST('22:00:00' AS TIME), CAST('06:00:00' AS TIME), 8.00, 1.00, 10, 5, 1, 0.3000),
    ('SHF_PT_S', 'ST_PT',  'PT-S',   N'Part-time Sáng 08:00 - 12:00',             CAST('08:00:00' AS TIME), CAST('12:00:00' AS TIME), 4.00, 0.50, 10, 5, 0, 0.0000),
    ('SHF_PT_C', 'ST_PT',  'PT-C',   N'Part-time Chiều 13:00 - 17:00',            CAST('13:00:00' AS TIME), CAST('17:00:00' AS TIME), 4.00, 0.50, 10, 5, 0, 0.0000),
    ('SHF_PT_T', 'ST_PT',  'PT-T',   N'Part-time Tối 18:00 - 22:00',              CAST('18:00:00' AS TIME), CAST('22:00:00' AS TIME), 4.00, 0.50, 10, 5, 0, 0.0000),
    ('SHF_PT_W', 'ST_PT',  'PT-WE',  N'Part-time Cuối tuần 08:00 - 17:00',        CAST('08:00:00' AS TIME), CAST('17:00:00' AS TIME), 8.00, 1.00, 10, 5, 0, 0.0000),
    ('SHF_G_SC', 'ST_GAY', 'GAY-SC', N'Ca gãy Sáng - Chiều 07:00-11:00 & 14:00-18:00', CAST('07:00:00' AS TIME), CAST('18:00:00' AS TIME), 8.00, 1.00, 10, 5, 0, 0.0000),
    ('SHF_G_ST', 'ST_GAY', 'GAY-ST', N'Ca gãy Sáng - Tối 08:00-12:00 & 17:00-21:00',   CAST('08:00:00' AS TIME), CAST('21:00:00' AS TIME), 8.00, 1.00, 10, 5, 0, 0.0000),
    ('SHF_G_CT', 'ST_GAY', 'GAY-CT', N'Ca gãy Chiều - Tối 11:00-14:00 & 17:00-21:00',  CAST('11:00:00' AS TIME), CAST('21:00:00' AS TIME), 7.00, 1.00, 10, 5, 0, 0.0000)
) AS src ([ShiftId], [ShiftTypeId], [ShiftCode], [DisplayName], [StartTime], [EndTime], [StandardHours], [WorkDayCredit], [GraceLateMinutes], [GraceEarlyMinutes], [IsOvernight], [NightShiftBonusRate])
ON tgt.[ShiftId] = src.[ShiftId]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([ShiftId], [ShiftTypeId], [ShiftCode], [DisplayName], [StartTime], [EndTime], [StandardHours], [WorkDayCredit], [GraceLateMinutes], [GraceEarlyMinutes], [IsOvernight], [NightShiftBonusRate])
    VALUES (src.[ShiftId], src.[ShiftTypeId], src.[ShiftCode], src.[DisplayName], src.[StartTime], src.[EndTime], src.[StandardHours], src.[WorkDayCredit], src.[GraceLateMinutes], src.[GraceEarlyMinutes], src.[IsOvernight], src.[NightShiftBonusRate]);
GO

-- Thêm mới: Khung giờ chi tiết của từng ca trong [WorkShiftSegment] (ca gãy, ca hành chính và Part-time cuối tuần có 2 khung giờ).
MERGE [dbo].[WorkShiftSegment] AS tgt
USING (VALUES
    ('SHF_HC',   1, CAST('08:00:00' AS TIME), CAST('12:00:00' AS TIME), 0),
    ('SHF_HC',   2, CAST('13:00:00' AS TIME), CAST('17:00:00' AS TIME), 0),
    ('SHF_S1',   1, CAST('06:00:00' AS TIME), CAST('14:00:00' AS TIME), 0),
    ('SHF_C1',   1, CAST('14:00:00' AS TIME), CAST('22:00:00' AS TIME), 0),
    ('SHF_D1',   1, CAST('22:00:00' AS TIME), CAST('06:00:00' AS TIME), 1),
    ('SHF_PT_S', 1, CAST('08:00:00' AS TIME), CAST('12:00:00' AS TIME), 0),
    ('SHF_PT_C', 1, CAST('13:00:00' AS TIME), CAST('17:00:00' AS TIME), 0),
    ('SHF_PT_T', 1, CAST('18:00:00' AS TIME), CAST('22:00:00' AS TIME), 0),
    ('SHF_PT_W', 1, CAST('08:00:00' AS TIME), CAST('12:00:00' AS TIME), 0),
    ('SHF_PT_W', 2, CAST('13:00:00' AS TIME), CAST('17:00:00' AS TIME), 0),
    ('SHF_G_SC', 1, CAST('07:00:00' AS TIME), CAST('11:00:00' AS TIME), 0),
    ('SHF_G_SC', 2, CAST('14:00:00' AS TIME), CAST('18:00:00' AS TIME), 0),
    ('SHF_G_ST', 1, CAST('08:00:00' AS TIME), CAST('12:00:00' AS TIME), 0),
    ('SHF_G_ST', 2, CAST('17:00:00' AS TIME), CAST('21:00:00' AS TIME), 0),
    ('SHF_G_CT', 1, CAST('11:00:00' AS TIME), CAST('14:00:00' AS TIME), 0),
    ('SHF_G_CT', 2, CAST('17:00:00' AS TIME), CAST('21:00:00' AS TIME), 0)
) AS src ([ShiftId], [SegmentOrder], [StartTime], [EndTime], [IsOvernight])
ON tgt.[ShiftId] = src.[ShiftId] AND tgt.[SegmentOrder] = src.[SegmentOrder]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([ShiftId], [SegmentOrder], [StartTime], [EndTime], [IsOvernight])
    VALUES (src.[ShiftId], src.[SegmentOrder], src.[StartTime], src.[EndTime], src.[IsOvernight]);
GO

-- 5.2. Danh mục bảo hiểm & loại nghỉ phép chuẩn Việt Nam
MERGE [dbo].[Insurance] AS tgt
USING (VALUES
    ('INS_BHXH', N'Bảo hiểm xã hội (BHXH)',        'Mandatory',    0.0800, 0.1750),
    ('INS_BHYT', N'Bảo hiểm y tế (BHYT)',          'Mandatory',    0.0150, 0.0300),
    ('INS_BHTN', N'Bảo hiểm thất nghiệp (BHTN)',   'Mandatory',    0.0100, 0.0100),
    ('INS_PVI',  N'Bảo hiểm sức khỏe bổ sung',     'Supplemental', 0.0000, 0.0000)
) AS src ([Id], [DisplayName], [InsuranceType], [EmployeeRate], [EmployerRate])
ON tgt.[Id] = src.[Id]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([Id], [DisplayName], [InsuranceType], [EmployeeRate], [EmployerRate])
    VALUES (src.[Id], src.[DisplayName], src.[InsuranceType], src.[EmployeeRate], src.[EmployerRate]);
GO

MERGE [dbo].[LeaveType] AS tgt
USING (VALUES
    ('LV_AL',  N'Nghỉ phép năm',       1, 12.00),
    ('LV_SL',  N'Nghỉ ốm (BHXH)',      0, 30.00),
    ('LV_ML',  N'Nghỉ thai sản',       0, 180.00),
    ('LV_UL',  N'Nghỉ không lương',    0, NULL),
    ('LV_WD',  N'Nghỉ cưới / việc riêng hưởng lương', 1, 3.00)
) AS src ([LeaveTypeId], [DisplayName], [IsPaid], [MaxDaysYear])
ON tgt.[LeaveTypeId] = src.[LeaveTypeId]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([LeaveTypeId], [DisplayName], [IsPaid], [MaxDaysYear]) VALUES (src.[LeaveTypeId], src.[DisplayName], src.[IsPaid], src.[MaxDaysYear]);
GO

-- 5.3. Cấu hình tính lương Việt Nam & 7 bậc thuế TNCN lũy tiến mặc định
IF NOT EXISTS (SELECT 1 FROM [dbo].[VnPayrollConfig] WHERE [ConfigName] = N'Cấu hình Lương & Thuế TNCN VN chuẩn')
BEGIN
    INSERT INTO [dbo].[VnPayrollConfig] (
        [ConfigName], [EffectiveFrom], [BaseReferenceSalary], [SocialHealthCapFactor],
        [Region1MinWage], [PersonalDeduction], [DependentDeduction]
    )
    VALUES (
        N'Cấu hình Lương & Thuế TNCN VN chuẩn', '2024-07-01', 2340000, 20,
        4960000, 11000000, 4400000
    );

    DECLARE @DefaultCfgId INT = SCOPE_IDENTITY();

    -- 7 bậc thuế TNCN lũy tiến từng phần chuẩn Tổng cục Thuế Việt Nam
    INSERT INTO [dbo].[VnPitTaxBracket] ([ConfigId], [BracketNo], [FromAmount], [ToAmount], [TaxRate], [QuickDeduction])
    VALUES
        (@DefaultCfgId, 1,        0,  5000000, 0.0500,        0),
        (@DefaultCfgId, 2,  5000000, 10000000, 0.1000,   250000),
        (@DefaultCfgId, 3, 10000000, 18000000, 0.1500,   750000),
        (@DefaultCfgId, 4, 18000000, 32000000, 0.2000,  1650000),
        (@DefaultCfgId, 5, 32000000, 52000000, 0.2500,  3250000),
        (@DefaultCfgId, 6, 52000000, 80000000, 0.3000,  5850000),
        (@DefaultCfgId, 7, 80000000,     NULL, 0.3500,  9850000);
END
GO

-- ============================================================================
-- PHẦN 6 (LÀM CUỐI): NHẮN TIN NỘI BỘ TRONG NỀN TẢNG (INTERNAL MESSAGING)
-- Lý do thêm mới: Đặt ở phần cuối theo đúng yêu cầu của người dùng, hỗ trợ
-- chat 1-1, nhóm dự án, kênh phòng ban và thảo luận gắn với To-do Task.
-- ============================================================================

-- Thêm mới: Bảng [ChatConversation] quản lý các cuộc hội thoại (Direct, Group, Department, Task).
-- Chỉnh sửa (tinh gọn theo góp ý của người dùng): bỏ cột [LastMessageAt] vì trùng với dữ liệu tin nhắn, lấy qua View.
IF OBJECT_ID(N'[dbo].[ChatConversation]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ChatConversation] (
        [ConversationId]   UNIQUEIDENTIFIER NOT NULL CONSTRAINT [DF_ChatConv_Id] DEFAULT (NEWSEQUENTIALID()),
        [ConversationType] VARCHAR(20)      NOT NULL, -- Direct (1-1), Group (Nhóm), Department (Phòng ban), Task (Theo nhiệm vụ)
        [Title]            NVARCHAR(200)    NULL,
        [IdDepartment]     VARCHAR(10)      NULL, -- Gắn với phòng ban nếu ConversationType = 'Department'
        [TaskId]           UNIQUEIDENTIFIER NULL, -- Gắn với To-do Task nếu ConversationType = 'Task'
        [CreatedBy]        VARCHAR(12)      NOT NULL,
        [CreateTime]       DATETIME         NOT NULL CONSTRAINT [DF_ChatConv_CreateTime] DEFAULT (GETDATE()),
        -- Đã bỏ cột [LastMessageAt]: thời điểm tin nhắn cuối được suy ra từ MAX([ChatMessage].[SentAt]) trong [vw_ChatMessageDetail], tránh lưu trùng dữ liệu.
        [IsArchived]       BIT              NOT NULL CONSTRAINT [DF_ChatConv_Archived] DEFAULT (0),
        CONSTRAINT [PK_ChatConversation] PRIMARY KEY CLUSTERED ([ConversationId] ASC),
        CONSTRAINT [FK_ChatConv_Creator]    FOREIGN KEY ([CreatedBy])    REFERENCES [dbo].[EmployeeInformation] ([Id]),
        CONSTRAINT [FK_ChatConv_Department] FOREIGN KEY ([IdDepartment]) REFERENCES [dbo].[Department] ([Id]),
        CONSTRAINT [FK_ChatConv_Task]       FOREIGN KEY ([TaskId])       REFERENCES [dbo].[TodoTask] ([TaskId]),
        CONSTRAINT [CK_ChatConv_Type]       CHECK ([ConversationType] IN ('Direct', 'Group', 'Department', 'Task'))
    );
END
GO

-- Thêm mới: Bảng [ChatMessage] lưu nội dung tin nhắn, hỗ trợ trả lời, chỉnh sửa và thu hồi.
IF OBJECT_ID(N'[dbo].[ChatMessage]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ChatMessage] (
        [MessageId]        BIGINT           IDENTITY(1,1) NOT NULL,
        [ConversationId]   UNIQUEIDENTIFIER NOT NULL,
        [SenderEmployeeId] VARCHAR(12)      NOT NULL,
        [MessageType]      VARCHAR(20)      NOT NULL CONSTRAINT [DF_ChatMsg_Type] DEFAULT ('Text'), -- Text, Image, File, System
        [Content]          NVARCHAR(MAX)    NULL,
        [ReplyToMessageId] BIGINT           NULL,
        [IsEdited]         BIT              NOT NULL CONSTRAINT [DF_ChatMsg_Edited] DEFAULT (0),
        [IsRecalled]       BIT              NOT NULL CONSTRAINT [DF_ChatMsg_Recalled] DEFAULT (0),
        [SentAt]           DATETIME2(0)     NOT NULL CONSTRAINT [DF_ChatMsg_SentAt] DEFAULT (SYSUTCDATETIME()),
        [EditedAt]         DATETIME2(0)     NULL,
        CONSTRAINT [PK_ChatMessage] PRIMARY KEY CLUSTERED ([MessageId] ASC),
        CONSTRAINT [FK_ChatMsg_Conversation] FOREIGN KEY ([ConversationId])   REFERENCES [dbo].[ChatConversation] ([ConversationId]),
        CONSTRAINT [FK_ChatMsg_Sender]       FOREIGN KEY ([SenderEmployeeId]) REFERENCES [dbo].[EmployeeInformation] ([Id]),
        CONSTRAINT [FK_ChatMsg_ReplyTo]      FOREIGN KEY ([ReplyToMessageId]) REFERENCES [dbo].[ChatMessage] ([MessageId]),
        CONSTRAINT [CK_ChatMsg_Type]         CHECK ([MessageType] IN ('Text', 'Image', 'File', 'System'))
    );

    CREATE NONCLUSTERED INDEX [IX_ChatMessage_Conv_SentAt]
        ON [dbo].[ChatMessage] ([ConversationId], [SentAt] DESC);
END
GO

-- Thêm mới: Bảng [ChatParticipant] quản lý thành viên, vai trò trong nhóm chat và dấu mốc tin nhắn đã đọc gần nhất.
IF OBJECT_ID(N'[dbo].[ChatParticipant]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ChatParticipant] (
        [ConversationId]    UNIQUEIDENTIFIER NOT NULL,
        [IdEmployee]        VARCHAR(12)      NOT NULL,
        [MemberRole]        VARCHAR(20)      NOT NULL CONSTRAINT [DF_ChatPart_Role] DEFAULT ('Member'), -- Owner, Admin, Member
        [IsMuted]           BIT              NOT NULL CONSTRAINT [DF_ChatPart_Muted] DEFAULT (0),
        [LastReadMessageId] BIGINT           NULL,
        [JoinedAt]          DATETIME2(0)     NOT NULL CONSTRAINT [DF_ChatPart_JoinedAt] DEFAULT (SYSUTCDATETIME()),
        [LeftAt]            DATETIME2(0)     NULL,
        CONSTRAINT [PK_ChatParticipant] PRIMARY KEY CLUSTERED ([ConversationId] ASC, [IdEmployee] ASC),
        CONSTRAINT [FK_ChatPart_Conversation] FOREIGN KEY ([ConversationId])    REFERENCES [dbo].[ChatConversation] ([ConversationId]),
        CONSTRAINT [FK_ChatPart_Employee]     FOREIGN KEY ([IdEmployee])        REFERENCES [dbo].[EmployeeInformation] ([Id]),
        CONSTRAINT [FK_ChatPart_LastReadMsg]  FOREIGN KEY ([LastReadMessageId]) REFERENCES [dbo].[ChatMessage] ([MessageId]),
        CONSTRAINT [CK_ChatPart_Role]         CHECK ([MemberRole] IN ('Owner', 'Admin', 'Member'))
    );
END
GO

-- Thêm mới: Bảng [ChatAttachment] quản lý tệp/hình ảnh đính kèm trong tin nhắn nội bộ.
IF OBJECT_ID(N'[dbo].[ChatAttachment]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ChatAttachment] (
        [AttachmentId] BIGINT        IDENTITY(1,1) NOT NULL,
        [MessageId]    BIGINT        NOT NULL,
        [FileName]     NVARCHAR(255) NOT NULL,
        [FileUrl]      NVARCHAR(500) NOT NULL,
        [MimeType]     VARCHAR(100)  NULL,
        [FileSizeBytes] BIGINT       NULL,
        [UploadedAt]   DATETIME2(0)  NOT NULL CONSTRAINT [DF_ChatAtt_UploadedAt] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_ChatAttachment] PRIMARY KEY CLUSTERED ([AttachmentId] ASC),
        CONSTRAINT [FK_ChatAtt_Message] FOREIGN KEY ([MessageId]) REFERENCES [dbo].[ChatMessage] ([MessageId])
    );
END
GO

-- Thêm mới: Bảng [ChatMessageRead] theo dõi chi tiết thời điểm đã xem của từng thành viên.
IF OBJECT_ID(N'[dbo].[ChatMessageRead]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ChatMessageRead] (
        [MessageId]  BIGINT       NOT NULL,
        [IdEmployee] VARCHAR(12)  NOT NULL,
        [ReadAt]     DATETIME2(0) NOT NULL CONSTRAINT [DF_ChatMsgRead_ReadAt] DEFAULT (SYSUTCDATETIME()),
        CONSTRAINT [PK_ChatMessageRead] PRIMARY KEY CLUSTERED ([MessageId] ASC, [IdEmployee] ASC),
        CONSTRAINT [FK_ChatMsgRead_Message]  FOREIGN KEY ([MessageId])  REFERENCES [dbo].[ChatMessage] ([MessageId]),
        CONSTRAINT [FK_ChatMsgRead_Employee] FOREIGN KEY ([IdEmployee]) REFERENCES [dbo].[EmployeeInformation] ([Id])
    );
END
GO

-- ============================================================================
-- PHẦN 6B: CÁC VIEW TỔNG HỢP (ĐẶT SAU PHẦN NHẮN TIN ĐỂ KHÔNG ĐẨY PHẦN NHẮN TIN RA KHỎI CUỐI DANH SÁCH BẢNG)
-- Lý do thêm mới theo góp ý của người dùng ("các bảng chỉ cần khóa chính/khóa ngoại, tạo View"):
-- các bảng giữ gọn, còn thông tin hiển thị đầy đủ (tên phòng ban, tên ca, địa chỉ theo Tỉnh/Quận/Phường...)
-- được ghép qua khóa chính/khóa ngoại trong các View dưới đây để API và báo cáo chỉ cần SELECT từ View.
-- ============================================================================

-- View 1: Địa chỉ nhân viên đầy đủ Phường/Xã -> Quận/Huyện -> Tỉnh/Thành từ duy nhất [EmployeeAddress].[WardId].
CREATE OR ALTER VIEW [dbo].[vw_EmployeeAddressDetail]
AS
SELECT
    a.[AddressId],
    a.[IdEmployee],
    e.[DisplayName]  AS [EmployeeName],
    a.[AddressType],
    CASE a.[AddressType]
        WHEN 'Permanent' THEN N'Thường trú'
        WHEN 'Temporary' THEN N'Tạm trú'
        WHEN 'Hometown'  THEN N'Quê quán'
    END              AS [AddressTypeName],
    a.[StreetAddress],
    w.[Id]           AS [WardId],
    w.[Code]         AS [WardCode],
    w.[Name]         AS [WardName],
    d.[Id]           AS [DistrictId],
    d.[Code]         AS [DistrictCode],
    d.[Name]         AS [DistrictName],
    p.[Id]           AS [ProvinceId],
    p.[Code]         AS [ProvinceCode],
    p.[Name]         AS [ProvinceName],
    CONCAT(a.[StreetAddress], N', ', w.[Name], N', ', d.[Name], N', ', p.[Name]) AS [FullAddress],
    a.[IsPrimary],
    a.[CreateTime]
FROM [dbo].[EmployeeAddress] a
INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = a.[IdEmployee]
INNER JOIN [dbo].[VnWard] w     ON w.[Id] = a.[WardId]
INNER JOIN [dbo].[VnDistrict] d ON d.[Id] = w.[DistrictId]
INNER JOIN [dbo].[VnProvince] p ON p.[Id] = d.[ProvinceId];
GO

-- View 2: Hồ sơ nhân viên tổng hợp (phòng ban, chức vụ, bậc lương, quản lý trực tiếp, liên hệ chính, địa chỉ chính).
CREATE OR ALTER VIEW [dbo].[vw_EmployeeProfile]
AS
SELECT
    e.[Id]             AS [IdEmployee],
    e.[UserId],
    e.[DisplayName],
    e.[Birthday],
    e.[Gender],
    e.[CitizenId],
    e.[TaxCode],
    e.[SocialInsuranceNo],
    e.[DependentCount],
    e.[HireDate],
    e.[EmploymentStatus],
    e.[IdDepartment],
    dep.[DisplayName]  AS [DepartmentName],
    dep.[ParentDepartmentId],
    e.[IdPosition],
    pos.[DisplayName]  AS [PositionName],
    pos.[JobTitle],
    pos.[HierarchyLevel] AS [PositionLevel],
    e.[IdLevelSalary],
    ls.[DisplayName]   AS [LevelSalaryName],
    e.[DirectManagerId],
    mgr.[DisplayName]  AS [DirectManagerName],
    ct.[PersonalPhone],
    ct.[WorkPhone],
    ct.[PersonalEmail],
    ct.[WorkEmail],
    ct.[EmergencyContactName],
    ct.[EmergencyPhone],
    ad.[AddressTypeName] AS [PrimaryAddressType],
    ad.[FullAddress]     AS [PrimaryAddress]
FROM [dbo].[EmployeeInformation] e
LEFT JOIN [dbo].[Department] dep      ON dep.[Id] = e.[IdDepartment]
LEFT JOIN [dbo].[CompanyPosition] pos ON pos.[Id] = e.[IdPosition]
LEFT JOIN [dbo].[LevelSalary] ls      ON ls.[Id] = e.[IdLevelSalary]
LEFT JOIN [dbo].[EmployeeInformation] mgr ON mgr.[Id] = e.[DirectManagerId]
OUTER APPLY (
    SELECT TOP 1 c.[PersonalPhone], c.[WorkPhone], c.[PersonalEmail], c.[WorkEmail], c.[EmergencyContactName], c.[EmergencyPhone]
    FROM [dbo].[EmployeeContact] c
    WHERE c.[IdEmployee] = e.[Id] AND c.[IsDeleted] = 0
    ORDER BY c.[IsPrimary] DESC, c.[ContactId] ASC
) ct
OUTER APPLY (
    SELECT TOP 1 v.[AddressTypeName], v.[FullAddress]
    FROM [dbo].[vw_EmployeeAddressDetail] v
    WHERE v.[IdEmployee] = e.[Id]
    ORDER BY v.[IsPrimary] DESC, v.[AddressId] ASC
) ad
WHERE e.[IsDeleted] = 0;
GO

-- View 3: Ca làm việc kèm loại ca và danh sách khung giờ (hỗ trợ Part-time và Ca gãy nhiều khung giờ).
CREATE OR ALTER VIEW [dbo].[vw_WorkShiftDetail]
AS
SELECT
    s.[ShiftId],
    s.[ShiftCode],
    s.[DisplayName]    AS [ShiftName],
    s.[ShiftTypeId],
    st.[DisplayName]   AS [ShiftTypeName],
    s.[StartTime],
    s.[EndTime],
    s.[StandardHours],
    s.[WorkDayCredit],
    s.[GraceLateMinutes],
    s.[GraceEarlyMinutes],
    s.[IsOvernight],
    s.[NightShiftBonusRate],
    ISNULL(seg.[SegmentCount], 0) AS [SegmentCount],
    seg.[SegmentTimes],
    s.[IsDeleted]
FROM [dbo].[WorkShift] s
INNER JOIN [dbo].[ShiftType] st ON st.[ShiftTypeId] = s.[ShiftTypeId]
OUTER APPLY (
    SELECT
        COUNT(*) AS [SegmentCount],
        STRING_AGG(CONCAT(CONVERT(VARCHAR(5), g.[StartTime], 108), N'-', CONVERT(VARCHAR(5), g.[EndTime], 108)), N' & ')
            WITHIN GROUP (ORDER BY g.[SegmentOrder]) AS [SegmentTimes]
    FROM [dbo].[WorkShiftSegment] g
    WHERE g.[ShiftId] = s.[ShiftId]
) seg;
GO

-- View 4: Chấm công chi tiết theo ca (nhân viên, phòng ban, ca, loại ca, khung giờ ca).
CREATE OR ALTER VIEW [dbo].[vw_AttendanceDetail]
AS
SELECT
    a.[AttendanceId],
    a.[WorkDate],
    a.[IdEmployee],
    e.[DisplayName]   AS [EmployeeName],
    e.[IdDepartment],
    dep.[DisplayName] AS [DepartmentName],
    a.[ShiftId],
    ws.[ShiftCode],
    ws.[ShiftName],
    ws.[ShiftTypeId],
    ws.[ShiftTypeName],
    ws.[SegmentTimes] AS [ShiftSegmentTimes],
    a.[CheckInTime],
    a.[CheckOutTime],
    a.[CheckInMethod],
    a.[LateMinutes],
    a.[EarlyLeaveMinutes],
    a.[WorkedHours],
    a.[OvertimeHours],
    a.[OvertimeType],
    a.[NightHours],
    a.[WorkDayEarned],
    a.[AttendanceStatus],
    a.[Note]
FROM [dbo].[AttendanceLog] a
INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = a.[IdEmployee]
LEFT JOIN [dbo].[Department] dep         ON dep.[Id] = e.[IdDepartment]
INNER JOIN [dbo].[vw_WorkShiftDetail] ws ON ws.[ShiftId] = a.[ShiftId];
GO

-- View 5: To-do Task chi tiết (người giao, người nhận, phòng ban, người kiểm thử, người đánh giá, task cha, điểm 10 & sao 5).
CREATE OR ALTER VIEW [dbo].[vw_TodoTaskDetail]
AS
SELECT
    t.[TaskId],
    t.[TaskCode],
    t.[Title],
    t.[ParentTaskId],
    pt.[TaskCode]      AS [ParentTaskCode],
    pt.[Title]         AS [ParentTaskTitle],
    t.[HierarchyLevel],
    t.[Priority],
    t.[Weight],
    t.[Status],
    CASE t.[Status]
        WHEN 'Assigned'  THEN N'Nhiệm vụ được giao'
        WHEN 'Testing'   THEN N'Kiểm thử'
        WHEN 'Completed' THEN N'Hoàn thành'
    END                AS [StatusName],
    t.[AssignedByEmployeeId],
    ab.[DisplayName]   AS [AssignedByName],
    t.[AssignedToEmployeeId],
    asn.[DisplayName]   AS [AssignedToName],
    t.[AssignedDepartmentId],
    dep.[DisplayName]  AS [AssignedDepartmentName],
    t.[TesterEmployeeId],
    te.[DisplayName]   AS [TesterName],
    t.[TestedAt],
    t.[TestResult],
    t.[Score10],
    t.[StarRating],
    t.[EvaluatedByEmployeeId],
    ev.[DisplayName]   AS [EvaluatedByName],
    t.[EvaluatedAt],
    t.[EvaluationComment],
    t.[StartDate],
    t.[DueDate],
    t.[CompletedAt],
    CASE WHEN t.[Status] = 'Completed' AND t.[DueDate] IS NOT NULL AND t.[CompletedAt] > t.[DueDate] THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS [IsLate]
FROM [dbo].[TodoTask] t
LEFT JOIN [dbo].[TodoTask] pt             ON pt.[TaskId] = t.[ParentTaskId]
LEFT JOIN [dbo].[EmployeeInformation] ab  ON ab.[Id] = t.[AssignedByEmployeeId]
LEFT JOIN [dbo].[EmployeeInformation] asn ON asn.[Id] = t.[AssignedToEmployeeId]
LEFT JOIN [dbo].[Department] dep          ON dep.[Id] = t.[AssignedDepartmentId]
LEFT JOIN [dbo].[EmployeeInformation] te  ON te.[Id] = t.[TesterEmployeeId]
LEFT JOIN [dbo].[EmployeeInformation] ev  ON ev.[Id] = t.[EvaluatedByEmployeeId]
WHERE t.[IsDeleted] = 0;
GO

-- View 6: KPI nhân viên theo kỳ kèm thông tin nhân viên, phòng ban và kỳ lương.
CREATE OR ALTER VIEW [dbo].[vw_EmployeeKpiDetail]
AS
SELECT
    k.[KpiSummaryId],
    k.[PeriodId],
    pp.[YearNum],
    pp.[MonthNum],
    pp.[FromDate],
    pp.[ToDate],
    k.[IdEmployee],
    e.[DisplayName]   AS [EmployeeName],
    e.[IdDepartment],
    dep.[DisplayName] AS [DepartmentName],
    k.[TotalTasks],
    k.[CompletedTasks],
    k.[OnTimeTasks],
    k.[TotalWeight],
    k.[KpiScore10],
    k.[KpiStar5],
    k.[KpiGrade],
    k.[KpiBonusRate],
    k.[KpiBonusAmount],
    k.[CalculatedAt]
FROM [dbo].[EmployeeKpiSummary] k
INNER JOIN [dbo].[PayrollPeriod] pp      ON pp.[PeriodId] = k.[PeriodId]
INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = k.[IdEmployee]
LEFT JOIN [dbo].[Department] dep         ON dep.[Id] = e.[IdDepartment];
GO

-- View 7: Bảng lương tổng hợp theo kỳ (nhân viên, phòng ban, chức vụ, kỳ lương, KPI).
CREATE OR ALTER VIEW [dbo].[vw_PayrollSummary]
AS
SELECT
    p.[Id]             AS [PayId],
    p.[PeriodId],
    pp.[YearNum],
    pp.[MonthNum],
    pp.[Status]        AS [PeriodStatus],
    p.[IdEmployee],
    e.[DisplayName]    AS [EmployeeName],
    e.[IdDepartment],
    dep.[DisplayName]  AS [DepartmentName],
    e.[IdPosition],
    pos.[DisplayName]  AS [PositionName],
    p.[BaseSalary],
    p.[InsuranceSalary],
    p.[TotalWorkDay],
    p.[ActualBasePay],
    p.[OvertimePay],
    p.[Allowance],
    p.[NonTaxableAllowance],
    p.[Bonus],
    p.[KpiBonus],
    k.[KpiScore10],
    k.[KpiStar5],
    k.[KpiGrade],
    p.[GrossSalary],
    p.[SocialInsurance],
    p.[HealthInsurance],
    p.[UnemploymentInsurance],
    p.[EmployerSocialInsurance],
    p.[EmployerHealthInsurance],
    p.[EmployerUnemploymentIns],
    p.[PersonalDeduction],
    p.[DependentDeduction],
    p.[TaxableIncome],
    p.[PIT],
    p.[OtherDeduction],
    p.[NetSalary],
    p.[PayrollStatus],
    p.[Date]
FROM [dbo].[Pay] p
INNER JOIN [dbo].[EmployeeInformation] e  ON e.[Id] = p.[IdEmployee]
LEFT JOIN [dbo].[Department] dep          ON dep.[Id] = e.[IdDepartment]
LEFT JOIN [dbo].[CompanyPosition] pos     ON pos.[Id] = e.[IdPosition]
LEFT JOIN [dbo].[PayrollPeriod] pp        ON pp.[PeriodId] = p.[PeriodId]
LEFT JOIN [dbo].[EmployeeKpiSummary] k    ON k.[PeriodId] = p.[PeriodId] AND k.[IdEmployee] = p.[IdEmployee]
WHERE ISNULL(p.[IsDeleted], 0) = 0;
GO

-- View 8: Tin nhắn nội bộ chi tiết (hội thoại, người gửi, tin trả lời, tệp đính kèm, thời điểm tin cuối của hội thoại).
CREATE OR ALTER VIEW [dbo].[vw_ChatMessageDetail]
AS
SELECT
    m.[MessageId],
    m.[ConversationId],
    c.[ConversationType],
    c.[Title]          AS [ConversationTitle],
    c.[IdDepartment],
    c.[TaskId],
    m.[SenderEmployeeId],
    se.[DisplayName]   AS [SenderName],
    m.[MessageType],
    CASE WHEN m.[IsRecalled] = 1 THEN N'[Tin nhắn đã được thu hồi]' ELSE m.[Content] END AS [Content],
    m.[ReplyToMessageId],
    m.[IsEdited],
    m.[IsRecalled],
    m.[SentAt],
    m.[EditedAt],
    ISNULL(att.[AttachmentCount], 0) AS [AttachmentCount],
    att.[AttachmentNames],
    lm.[LastMessageAt]
FROM [dbo].[ChatMessage] m
INNER JOIN [dbo].[ChatConversation] c     ON c.[ConversationId] = m.[ConversationId]
INNER JOIN [dbo].[EmployeeInformation] se ON se.[Id] = m.[SenderEmployeeId]
OUTER APPLY (
    SELECT COUNT(*) AS [AttachmentCount],
           STRING_AGG(CAST(x.[FileName] AS NVARCHAR(MAX)), N'; ') AS [AttachmentNames]
    FROM [dbo].[ChatAttachment] x
    WHERE x.[MessageId] = m.[MessageId]
) att
OUTER APPLY (
    SELECT MAX(m2.[SentAt]) AS [LastMessageAt]
    FROM [dbo].[ChatMessage] m2
    WHERE m2.[ConversationId] = m.[ConversationId]
) lm;
GO

-- ============================================================================
-- PHẦN 7: PHÂN QUYỀN SQL SERVER ROLE TRÊN [HRM] (ĐỒNG BỘ VỚI [UserManagement])
-- Lý do thêm mới: Thực thi phân tầng quyền trực tiếp ở tầng SQL Server cho
-- từng vai trò db_hrm_* khớp hoàn toàn với bảng [SqlRoleMappings].
-- ============================================================================

GRANT CONTROL ON SCHEMA::[dbo] TO [db_hrm_sysadmin];
GRANT SELECT, INSERT, UPDATE ON SCHEMA::[dbo] TO [db_hrm_hr_manager];
GRANT SELECT ON SCHEMA::[dbo] TO [db_hrm_auditor];
DENY  INSERT, UPDATE, DELETE ON SCHEMA::[dbo] TO [db_hrm_auditor];

GRANT EXECUTE ON OBJECT::[dbo].[sp_CalculateEmployeeKpiFromTasks] TO [db_hrm_hr_manager], [db_hrm_payroll_officer], [db_hrm_dept_manager];
GRANT EXECUTE ON OBJECT::[dbo].[sp_CalculateVnPayroll]            TO [db_hrm_payroll_officer];
DENY  EXECUTE ON OBJECT::[dbo].[sp_CalculateVnPayroll]            TO [db_hrm_employee], [db_hrm_auditor], [db_hrm_team_lead];
GO

-- Cấp quyền SELECT trên các View tổng hợp cho các vai trò SQL Server phù hợp (thêm mới cùng bộ View ở trên).
-- Nhân viên thường không được SELECT trực tiếp các View chứa lương/hồ sơ toàn công ty; dữ liệu cá nhân do API lọc theo EmployeeId.
GRANT SELECT ON OBJECT::[dbo].[vw_EmployeeAddressDetail] TO [db_hrm_hr_manager], [db_hrm_dept_manager], [db_hrm_auditor];
GRANT SELECT ON OBJECT::[dbo].[vw_EmployeeProfile]       TO [db_hrm_hr_manager], [db_hrm_dept_manager], [db_hrm_auditor];
GRANT SELECT ON OBJECT::[dbo].[vw_WorkShiftDetail]       TO [db_hrm_hr_manager], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_payroll_officer], [db_hrm_employee], [db_hrm_auditor];
GRANT SELECT ON OBJECT::[dbo].[vw_AttendanceDetail]      TO [db_hrm_hr_manager], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_payroll_officer], [db_hrm_auditor];
GRANT SELECT ON OBJECT::[dbo].[vw_TodoTaskDetail]        TO [db_hrm_hr_manager], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_auditor];
GRANT SELECT ON OBJECT::[dbo].[vw_EmployeeKpiDetail]     TO [db_hrm_hr_manager], [db_hrm_dept_manager], [db_hrm_payroll_officer], [db_hrm_auditor];
GRANT SELECT ON OBJECT::[dbo].[vw_PayrollSummary]        TO [db_hrm_payroll_officer], [db_hrm_auditor];
GRANT SELECT ON OBJECT::[dbo].[vw_ChatMessageDetail]     TO [db_hrm_hr_manager], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee];
GO


-- ============================================================================
-- PHẦN MỞ RỘNG: ĐA CÔNG TY (CompanyId) & CÁC PHÂN HỆ HRM BỔ SUNG
-- Thêm mới: Vi phạm & Kỷ luật, Khen thưởng, Hợp đồng lao động, Tài sản cấp phát,
-- Đào tạo, Tuyển dụng cơ bản, Đánh giá định kỳ, Thông báo nội bộ, Nhật ký thay đổi.
-- ============================================================================
USE [HRM];
GO

-- 1. Nâng cấp tương thích ngược: bổ sung cột [CompanyId] cho các bảng nghiệp vụ cốt lõi nếu chưa có
IF COL_LENGTH(N'dbo.Department', N'CompanyId') IS NULL
    ALTER TABLE [dbo].[Department] ADD [CompanyId] VARCHAR(50) NOT NULL CONSTRAINT [DF_Department_CompanyId] DEFAULT 'CMP_A';
IF COL_LENGTH(N'dbo.CompanyPosition', N'CompanyId') IS NULL
    ALTER TABLE [dbo].[CompanyPosition] ADD [CompanyId] VARCHAR(50) NOT NULL CONSTRAINT [DF_CompanyPosition_CompanyId] DEFAULT 'CMP_A';
IF COL_LENGTH(N'dbo.EmployeeInformation', N'CompanyId') IS NULL
    ALTER TABLE [dbo].[EmployeeInformation] ADD [CompanyId] VARCHAR(50) NOT NULL CONSTRAINT [DF_EmployeeInformation_CompanyId] DEFAULT 'CMP_A';
IF COL_LENGTH(N'dbo.WorkShift', N'CompanyId') IS NULL
    ALTER TABLE [dbo].[WorkShift] ADD [CompanyId] VARCHAR(50) NOT NULL CONSTRAINT [DF_WorkShift_CompanyId] DEFAULT 'CMP_A';
IF COL_LENGTH(N'dbo.EmployeeShiftAssignment', N'CompanyId') IS NULL
    ALTER TABLE [dbo].[EmployeeShiftAssignment] ADD [CompanyId] VARCHAR(50) NOT NULL CONSTRAINT [DF_EmployeeShiftAssignment_CompanyId] DEFAULT 'CMP_A';
IF COL_LENGTH(N'dbo.AttendanceLog', N'CompanyId') IS NULL
    ALTER TABLE [dbo].[AttendanceLog] ADD [CompanyId] VARCHAR(50) NOT NULL CONSTRAINT [DF_AttendanceLog_CompanyId] DEFAULT 'CMP_A';
IF COL_LENGTH(N'dbo.AttendanceDailySummary', N'CompanyId') IS NULL
    ALTER TABLE [dbo].[AttendanceDailySummary] ADD [CompanyId] VARCHAR(50) NOT NULL CONSTRAINT [DF_AttendanceDailySummary_CompanyId] DEFAULT 'CMP_A';
IF COL_LENGTH(N'dbo.TodoTask', N'CompanyId') IS NULL
    ALTER TABLE [dbo].[TodoTask] ADD [CompanyId] VARCHAR(50) NOT NULL CONSTRAINT [DF_TodoTask_CompanyId] DEFAULT 'CMP_A';
IF COL_LENGTH(N'dbo.EmployeeKpi', N'CompanyId') IS NULL
    ALTER TABLE [dbo].[EmployeeKpi] ADD [CompanyId] VARCHAR(50) NOT NULL CONSTRAINT [DF_EmployeeKpi_CompanyId] DEFAULT 'CMP_A';
IF COL_LENGTH(N'dbo.PayrollPeriod', N'CompanyId') IS NULL
    ALTER TABLE [dbo].[PayrollPeriod] ADD [CompanyId] VARCHAR(50) NOT NULL CONSTRAINT [DF_PayrollPeriod_CompanyId] DEFAULT 'CMP_A';
IF COL_LENGTH(N'dbo.PayrollSlip', N'CompanyId') IS NULL
    ALTER TABLE [dbo].[PayrollSlip] ADD [CompanyId] VARCHAR(50) NOT NULL CONSTRAINT [DF_PayrollSlip_CompanyId] DEFAULT 'CMP_A';
IF COL_LENGTH(N'dbo.ChatConversation', N'CompanyId') IS NULL
    ALTER TABLE [dbo].[ChatConversation] ADD [CompanyId] VARCHAR(50) NOT NULL CONSTRAINT [DF_ChatConversation_CompanyId] DEFAULT 'CMP_A';
GO

-- 2. Phân hệ Vi phạm & Kỷ luật (liên kết trừ lương và trừ điểm KPI khi được duyệt)
IF OBJECT_ID(N'[dbo].[ViolationType]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[ViolationType] (
        [Id]                      VARCHAR(50)    NOT NULL CONSTRAINT [PK_ViolationType] PRIMARY KEY,
        [CompanyId]               VARCHAR(50)    NOT NULL CONSTRAINT [DF_ViolationType_CompanyId] DEFAULT 'CMP_A',
        [Code]                    VARCHAR(50)    NOT NULL,
        [DisplayName]             NVARCHAR(150)  NOT NULL,
        [SeverityLevel]           INT            NOT NULL CONSTRAINT [DF_ViolationType_Severity] DEFAULT 1,
        [DefaultPenaltyAmount]    DECIMAL(18,2)  NOT NULL CONSTRAINT [DF_ViolationType_Penalty] DEFAULT 0,
        [DefaultKpiPenaltyPoints] DECIMAL(5,2)   NOT NULL CONSTRAINT [DF_ViolationType_KpiPts] DEFAULT 0,
        [IsDeleted]               BIT            NOT NULL CONSTRAINT [DF_ViolationType_IsDeleted] DEFAULT 0,
        [CreateTime]              DATETIME2(0)   NOT NULL CONSTRAINT [DF_ViolationType_CreateTime] DEFAULT SYSDATETIME()
    );
END
GO

IF OBJECT_ID(N'[dbo].[EmployeeViolation]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeViolation] (
        [Id]                INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_EmployeeViolation] PRIMARY KEY,
        [CompanyId]         VARCHAR(50)       NOT NULL CONSTRAINT [DF_EmployeeViolation_CompanyId] DEFAULT 'CMP_A',
        [IdEmployee]        VARCHAR(50)       NOT NULL CONSTRAINT [FK_EmployeeViolation_Emp] REFERENCES [dbo].[EmployeeInformation]([Id]),
        [IdViolationType]   VARCHAR(50)       NOT NULL CONSTRAINT [FK_EmployeeViolation_Type] REFERENCES [dbo].[ViolationType]([Id]),
        [ViolationDate]     DATE              NOT NULL,
        [Description]       NVARCHAR(500)     NULL,
        [EvidenceUrl]       NVARCHAR(500)     NULL,
        [PenaltyAmount]     DECIMAL(18,2)     NOT NULL CONSTRAINT [DF_EmployeeViolation_Penalty] DEFAULT 0,
        [KpiPenaltyPoints]  DECIMAL(5,2)      NOT NULL CONSTRAINT [DF_EmployeeViolation_KpiPts] DEFAULT 0,
        [ApprovalStatus]    VARCHAR(20)       NOT NULL CONSTRAINT [DF_EmployeeViolation_Status] DEFAULT 'Pending'
                            CONSTRAINT [CK_EmployeeViolation_Status] CHECK ([ApprovalStatus] IN ('Pending', 'Approved', 'Rejected')),
        [ApprovedBy]        VARCHAR(50)       NULL,
        [ApprovedAt]        DATETIME2(0)      NULL,
        [IsDeleted]         BIT               NOT NULL CONSTRAINT [DF_EmployeeViolation_IsDeleted] DEFAULT 0,
        [CreateTime]        DATETIME2(0)      NOT NULL CONSTRAINT [DF_EmployeeViolation_CreateTime] DEFAULT SYSDATETIME(),
        [UpdateTime]        DATETIME2(0)      NULL,
        [UpdateBy]          VARCHAR(50)       NULL
    );
    CREATE INDEX [IX_EmployeeViolation_Company_Emp] ON [dbo].[EmployeeViolation]([CompanyId], [IdEmployee], [ViolationDate]);
END
GO

-- 3. Phân hệ Khen thưởng (liên kết cộng thưởng lương và cộng điểm KPI khi được duyệt)
IF OBJECT_ID(N'[dbo].[RewardType]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[RewardType] (
        [Id]                     VARCHAR(50)    NOT NULL CONSTRAINT [PK_RewardType] PRIMARY KEY,
        [CompanyId]              VARCHAR(50)    NOT NULL CONSTRAINT [DF_RewardType_CompanyId] DEFAULT 'CMP_A',
        [Code]                   VARCHAR(50)    NOT NULL,
        [DisplayName]            NVARCHAR(150)  NOT NULL,
        [DefaultBonusAmount]     DECIMAL(18,2)  NOT NULL CONSTRAINT [DF_RewardType_Bonus] DEFAULT 0,
        [DefaultKpiBonusPoints]  DECIMAL(5,2)   NOT NULL CONSTRAINT [DF_RewardType_KpiPts] DEFAULT 0,
        [IsDeleted]              BIT            NOT NULL CONSTRAINT [DF_RewardType_IsDeleted] DEFAULT 0,
        [CreateTime]             DATETIME2(0)   NOT NULL CONSTRAINT [DF_RewardType_CreateTime] DEFAULT SYSDATETIME()
    );
END
GO

IF OBJECT_ID(N'[dbo].[EmployeeReward]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeReward] (
        [Id]                INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_EmployeeReward] PRIMARY KEY,
        [CompanyId]         VARCHAR(50)       NOT NULL CONSTRAINT [DF_EmployeeReward_CompanyId] DEFAULT 'CMP_A',
        [IdEmployee]        VARCHAR(50)       NOT NULL CONSTRAINT [FK_EmployeeReward_Emp] REFERENCES [dbo].[EmployeeInformation]([Id]),
        [IdRewardType]      VARCHAR(50)       NOT NULL CONSTRAINT [FK_EmployeeReward_Type] REFERENCES [dbo].[RewardType]([Id]),
        [RewardDate]        DATE              NOT NULL,
        [Reason]            NVARCHAR(500)     NULL,
        [BonusAmount]       DECIMAL(18,2)     NOT NULL CONSTRAINT [DF_EmployeeReward_Bonus] DEFAULT 0,
        [KpiBonusPoints]    DECIMAL(5,2)      NOT NULL CONSTRAINT [DF_EmployeeReward_KpiPts] DEFAULT 0,
        [ApprovalStatus]    VARCHAR(20)       NOT NULL CONSTRAINT [DF_EmployeeReward_Status] DEFAULT 'Pending'
                            CONSTRAINT [CK_EmployeeReward_Status] CHECK ([ApprovalStatus] IN ('Pending', 'Approved', 'Rejected')),
        [ApprovedBy]        VARCHAR(50)       NULL,
        [ApprovedAt]        DATETIME2(0)      NULL,
        [IsDeleted]         BIT               NOT NULL CONSTRAINT [DF_EmployeeReward_IsDeleted] DEFAULT 0,
        [CreateTime]        DATETIME2(0)      NOT NULL CONSTRAINT [DF_EmployeeReward_CreateTime] DEFAULT SYSDATETIME(),
        [UpdateTime]        DATETIME2(0)      NULL,
        [UpdateBy]          VARCHAR(50)       NULL
    );
    CREATE INDEX [IX_EmployeeReward_Company_Emp] ON [dbo].[EmployeeReward]([CompanyId], [IdEmployee], [RewardDate]);
END
GO

-- 4. Phân hệ Hợp đồng lao động (vòng đời & cảnh báo gia hạn)
IF OBJECT_ID(N'[dbo].[EmploymentContract]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmploymentContract] (
        [Id]                INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_EmploymentContract] PRIMARY KEY,
        [CompanyId]         VARCHAR(50)       NOT NULL CONSTRAINT [DF_EmploymentContract_CompanyId] DEFAULT 'CMP_A',
        [IdEmployee]        VARCHAR(50)       NOT NULL CONSTRAINT [FK_EmploymentContract_Emp] REFERENCES [dbo].[EmployeeInformation]([Id]),
        [ContractNumber]    VARCHAR(60)       NOT NULL,
        [ContractType]      VARCHAR(40)       NOT NULL,
        [StartDate]         DATE              NOT NULL,
        [EndDate]           DATE              NULL,
        [BaseSalary]        DECIMAL(18,2)     NOT NULL DEFAULT 0,
        [InsuranceSalary]   DECIMAL(18,2)     NOT NULL DEFAULT 0,
        [ContractStatus]    VARCHAR(20)       NOT NULL CONSTRAINT [DF_EmploymentContract_Status] DEFAULT 'Active'
                            CONSTRAINT [CK_EmploymentContract_Status] CHECK ([ContractStatus] IN ('Draft', 'Active', 'ExpiringSoon', 'Expired', 'Terminated', 'Renewed')),
        [SignedDate]        DATE              NULL,
        [RenewalAlertDays]  INT               NOT NULL CONSTRAINT [DF_EmploymentContract_Alert] DEFAULT 30,
        [Note]              NVARCHAR(500)     NULL,
        [IsDeleted]         BIT               NOT NULL CONSTRAINT [DF_EmploymentContract_IsDeleted] DEFAULT 0,
        [CreateTime]        DATETIME2(0)      NOT NULL CONSTRAINT [DF_EmploymentContract_CreateTime] DEFAULT SYSDATETIME(),
        [UpdateTime]        DATETIME2(0)      NULL,
        [UpdateBy]          VARCHAR(50)       NULL
    );
    CREATE INDEX [IX_EmploymentContract_Company_EndDate] ON [dbo].[EmploymentContract]([CompanyId], [EndDate]);
END
GO

-- 5. Phân hệ Tài sản cấp phát & thu hồi
IF OBJECT_ID(N'[dbo].[CompanyAsset]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[CompanyAsset] (
        [Id]                VARCHAR(50)    NOT NULL CONSTRAINT [PK_CompanyAsset] PRIMARY KEY,
        [CompanyId]         VARCHAR(50)    NOT NULL CONSTRAINT [DF_CompanyAsset_CompanyId] DEFAULT 'CMP_A',
        [AssetCode]         VARCHAR(50)    NOT NULL,
        [DisplayName]       NVARCHAR(150)  NOT NULL,
        [Category]          NVARCHAR(80)   NULL,
        [SerialNumber]      VARCHAR(100)   NULL,
        [PurchaseDate]      DATE           NULL,
        [AssetStatus]       VARCHAR(20)    NOT NULL CONSTRAINT [DF_CompanyAsset_Status] DEFAULT 'Available'
                            CONSTRAINT [CK_CompanyAsset_Status] CHECK ([AssetStatus] IN ('Available', 'Assigned', 'Maintenance', 'Retired')),
        [IsDeleted]         BIT            NOT NULL CONSTRAINT [DF_CompanyAsset_IsDeleted] DEFAULT 0,
        [CreateTime]        DATETIME2(0)   NOT NULL CONSTRAINT [DF_CompanyAsset_CreateTime] DEFAULT SYSDATETIME(),
        [UpdateTime]        DATETIME2(0)   NULL,
        [UpdateBy]          VARCHAR(50)    NULL
    );
END
GO

IF OBJECT_ID(N'[dbo].[EmployeeAssetAssignment]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeAssetAssignment] (
        [Id]                  INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_EmployeeAssetAssignment] PRIMARY KEY,
        [CompanyId]           VARCHAR(50)       NOT NULL CONSTRAINT [DF_EmployeeAssetAssignment_CompanyId] DEFAULT 'CMP_A',
        [IdAsset]             VARCHAR(50)       NOT NULL CONSTRAINT [FK_EmployeeAssetAssignment_Asset] REFERENCES [dbo].[CompanyAsset]([Id]),
        [IdEmployee]          VARCHAR(50)       NOT NULL CONSTRAINT [FK_EmployeeAssetAssignment_Emp] REFERENCES [dbo].[EmployeeInformation]([Id]),
        [AssignedDate]        DATE              NOT NULL,
        [ExpectedReturnDate]  DATE              NULL,
        [ReturnedDate]        DATE              NULL,
        [ConditionOnAssign]   NVARCHAR(200)     NULL,
        [ConditionOnReturn]   NVARCHAR(200)     NULL,
        [Status]              VARCHAR(20)       NOT NULL CONSTRAINT [DF_EmployeeAssetAssignment_Status] DEFAULT 'Assigned',
        [IsDeleted]           BIT               NOT NULL CONSTRAINT [DF_EmployeeAssetAssignment_IsDeleted] DEFAULT 0,
        [CreateTime]          DATETIME2(0)      NOT NULL CONSTRAINT [DF_EmployeeAssetAssignment_CreateTime] DEFAULT SYSDATETIME(),
        [UpdateTime]          DATETIME2(0)      NULL,
        [UpdateBy]            VARCHAR(50)       NULL
    );
END
GO

-- 6. Phân hệ Đào tạo (khóa học & ghi danh)
IF OBJECT_ID(N'[dbo].[TrainingCourse]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[TrainingCourse] (
        [Id]                VARCHAR(50)    NOT NULL CONSTRAINT [PK_TrainingCourse] PRIMARY KEY,
        [CompanyId]         VARCHAR(50)    NOT NULL CONSTRAINT [DF_TrainingCourse_CompanyId] DEFAULT 'CMP_A',
        [CourseCode]        VARCHAR(50)    NOT NULL,
        [DisplayName]       NVARCHAR(200)  NOT NULL,
        [Trainer]           NVARCHAR(150)  NULL,
        [StartDate]         DATE           NOT NULL,
        [EndDate]           DATE           NULL,
        [Status]            VARCHAR(20)    NOT NULL CONSTRAINT [DF_TrainingCourse_Status] DEFAULT 'Planned',
        [IsDeleted]         BIT            NOT NULL CONSTRAINT [DF_TrainingCourse_IsDeleted] DEFAULT 0,
        [CreateTime]        DATETIME2(0)   NOT NULL CONSTRAINT [DF_TrainingCourse_CreateTime] DEFAULT SYSDATETIME()
    );
END
GO

IF OBJECT_ID(N'[dbo].[TrainingEnrollment]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[TrainingEnrollment] (
        [Id]                 INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_TrainingEnrollment] PRIMARY KEY,
        [CompanyId]          VARCHAR(50)       NOT NULL CONSTRAINT [DF_TrainingEnrollment_CompanyId] DEFAULT 'CMP_A',
        [IdCourse]           VARCHAR(50)       NOT NULL CONSTRAINT [FK_TrainingEnrollment_Course] REFERENCES [dbo].[TrainingCourse]([Id]),
        [IdEmployee]         VARCHAR(50)       NOT NULL CONSTRAINT [FK_TrainingEnrollment_Emp] REFERENCES [dbo].[EmployeeInformation]([Id]),
        [EnrollmentStatus]   VARCHAR(20)       NOT NULL CONSTRAINT [DF_TrainingEnrollment_Status] DEFAULT 'Enrolled',
        [Score]              DECIMAL(5,2)      NULL,
        [CertificateIssued]  BIT               NOT NULL CONSTRAINT [DF_TrainingEnrollment_Cert] DEFAULT 0,
        [CompletedAt]        DATETIME2(0)      NULL,
        [IsDeleted]          BIT               NOT NULL CONSTRAINT [DF_TrainingEnrollment_IsDeleted] DEFAULT 0,
        [CreateTime]         DATETIME2(0)      NOT NULL CONSTRAINT [DF_TrainingEnrollment_CreateTime] DEFAULT SYSDATETIME()
    );
END
GO

-- 7. Phân hệ Tuyển dụng cơ bản
IF OBJECT_ID(N'[dbo].[JobPosting]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[JobPosting] (
        [Id]                VARCHAR(50)    NOT NULL CONSTRAINT [PK_JobPosting] PRIMARY KEY,
        [CompanyId]         VARCHAR(50)    NOT NULL CONSTRAINT [DF_JobPosting_CompanyId] DEFAULT 'CMP_A',
        [IdDepartment]      VARCHAR(50)    NULL     CONSTRAINT [FK_JobPosting_Dept] REFERENCES [dbo].[Department]([Id]),
        [IdPosition]        VARCHAR(50)    NULL     CONSTRAINT [FK_JobPosting_Pos] REFERENCES [dbo].[CompanyPosition]([Id]),
        [Title]             NVARCHAR(200)  NOT NULL,
        [Headcount]         INT            NOT NULL CONSTRAINT [DF_JobPosting_Headcount] DEFAULT 1,
        [Status]            VARCHAR(20)    NOT NULL CONSTRAINT [DF_JobPosting_Status] DEFAULT 'Open',
        [OpenDate]          DATE           NOT NULL,
        [CloseDate]         DATE           NULL,
        [IsDeleted]         BIT            NOT NULL CONSTRAINT [DF_JobPosting_IsDeleted] DEFAULT 0,
        [CreateTime]        DATETIME2(0)   NOT NULL CONSTRAINT [DF_JobPosting_CreateTime] DEFAULT SYSDATETIME()
    );
END
GO

IF OBJECT_ID(N'[dbo].[CandidateApplication]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[CandidateApplication] (
        [Id]                INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_CandidateApplication] PRIMARY KEY,
        [CompanyId]         VARCHAR(50)       NOT NULL CONSTRAINT [DF_CandidateApplication_CompanyId] DEFAULT 'CMP_A',
        [IdJobPosting]      VARCHAR(50)       NOT NULL CONSTRAINT [FK_CandidateApplication_Job] REFERENCES [dbo].[JobPosting]([Id]),
        [FullName]          NVARCHAR(150)     NOT NULL,
        [Email]             NVARCHAR(150)     NULL,
        [Phone]             VARCHAR(30)       NULL,
        [Stage]             VARCHAR(30)       NOT NULL CONSTRAINT [DF_CandidateApplication_Stage] DEFAULT 'Applied',
        [InterviewScore]    DECIMAL(5,2)      NULL,
        [Note]              NVARCHAR(500)     NULL,
        [IsDeleted]         BIT               NOT NULL CONSTRAINT [DF_CandidateApplication_IsDeleted] DEFAULT 0,
        [CreateTime]        DATETIME2(0)      NOT NULL CONSTRAINT [DF_CandidateApplication_CreateTime] DEFAULT SYSDATETIME()
    );
END
GO

-- 8. Phân hệ Đánh giá định kỳ
IF OBJECT_ID(N'[dbo].[PerformanceReviewCycle]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[PerformanceReviewCycle] (
        [Id]                VARCHAR(50)    NOT NULL CONSTRAINT [PK_PerformanceReviewCycle] PRIMARY KEY,
        [CompanyId]         VARCHAR(50)    NOT NULL CONSTRAINT [DF_PerformanceReviewCycle_CompanyId] DEFAULT 'CMP_A',
        [CycleName]         NVARCHAR(150)  NOT NULL,
        [StartDate]         DATE           NOT NULL,
        [EndDate]           DATE           NOT NULL,
        [Status]            VARCHAR(20)    NOT NULL CONSTRAINT [DF_PerformanceReviewCycle_Status] DEFAULT 'Open',
        [IsDeleted]         BIT            NOT NULL CONSTRAINT [DF_PerformanceReviewCycle_IsDeleted] DEFAULT 0,
        [CreateTime]        DATETIME2(0)   NOT NULL CONSTRAINT [DF_PerformanceReviewCycle_CreateTime] DEFAULT SYSDATETIME()
    );
END
GO

IF OBJECT_ID(N'[dbo].[PerformanceReview]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[PerformanceReview] (
        [Id]                INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_PerformanceReview] PRIMARY KEY,
        [CompanyId]         VARCHAR(50)       NOT NULL CONSTRAINT [DF_PerformanceReview_CompanyId] DEFAULT 'CMP_A',
        [IdCycle]           VARCHAR(50)       NOT NULL CONSTRAINT [FK_PerformanceReview_Cycle] REFERENCES [dbo].[PerformanceReviewCycle]([Id]),
        [IdEmployee]        VARCHAR(50)       NOT NULL CONSTRAINT [FK_PerformanceReview_Emp] REFERENCES [dbo].[EmployeeInformation]([Id]),
        [ReviewerId]        VARCHAR(50)       NULL     CONSTRAINT [FK_PerformanceReview_Reviewer] REFERENCES [dbo].[EmployeeInformation]([Id]),
        [SelfScore]         DECIMAL(5,2)      NULL,
        [ManagerScore]      DECIMAL(5,2)      NULL,
        [FinalScore]        DECIMAL(5,2)      NULL,
        [Summary]           NVARCHAR(1000)    NULL,
        [Status]            VARCHAR(20)       NOT NULL CONSTRAINT [DF_PerformanceReview_Status] DEFAULT 'Draft',
        [IsDeleted]         BIT               NOT NULL CONSTRAINT [DF_PerformanceReview_IsDeleted] DEFAULT 0,
        [CreateTime]        DATETIME2(0)      NOT NULL CONSTRAINT [DF_PerformanceReview_CreateTime] DEFAULT SYSDATETIME()
    );
END
GO

-- 9. Thông báo nội bộ & Nhật ký thay đổi (Audit)
IF OBJECT_ID(N'[dbo].[InternalAnnouncement]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[InternalAnnouncement] (
        [Id]                INT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_InternalAnnouncement] PRIMARY KEY,
        [CompanyId]         VARCHAR(50)       NOT NULL CONSTRAINT [DF_InternalAnnouncement_CompanyId] DEFAULT 'CMP_A',
        [Title]             NVARCHAR(200)     NOT NULL,
        [Content]           NVARCHAR(MAX)     NOT NULL,
        [Priority]          VARCHAR(20)       NOT NULL CONSTRAINT [DF_InternalAnnouncement_Priority] DEFAULT 'Normal',
        [PublishedBy]       VARCHAR(50)       NULL,
        [PublishedAt]       DATETIME2(0)      NOT NULL CONSTRAINT [DF_InternalAnnouncement_PublishedAt] DEFAULT SYSDATETIME(),
        [ExpiresAt]         DATETIME2(0)      NULL,
        [IsPinned]          BIT               NOT NULL CONSTRAINT [DF_InternalAnnouncement_IsPinned] DEFAULT 0,
        [IsDeleted]         BIT               NOT NULL CONSTRAINT [DF_InternalAnnouncement_IsDeleted] DEFAULT 0,
        [CreateTime]        DATETIME2(0)      NOT NULL CONSTRAINT [DF_InternalAnnouncement_CreateTime] DEFAULT SYSDATETIME()
    );
END
GO

IF OBJECT_ID(N'[dbo].[HrmAuditLog]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[HrmAuditLog] (
        [Id]                BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT [PK_HrmAuditLog] PRIMARY KEY,
        [CompanyId]         VARCHAR(50)          NOT NULL CONSTRAINT [DF_HrmAuditLog_CompanyId] DEFAULT 'CMP_A',
        [TableName]         VARCHAR(100)         NOT NULL,
        [RecordId]          VARCHAR(100)         NOT NULL,
        [Action]            VARCHAR(30)          NOT NULL,
        [ActorUserId]       UNIQUEIDENTIFIER     NULL,
        [OldValuesJson]     NVARCHAR(MAX)        NULL,
        [NewValuesJson]     NVARCHAR(MAX)        NULL,
        [CreateTime]        DATETIME2(0)         NOT NULL CONSTRAINT [DF_HrmAuditLog_CreateTime] DEFAULT SYSDATETIME()
    );
    CREATE INDEX [IX_HrmAuditLog_Company_Table] ON [dbo].[HrmAuditLog]([CompanyId], [TableName], [CreateTime] DESC);
END
GO

-- 10. Bộ View tổng hợp cho các phân hệ mới (gắn sẵn CompanyId phục vụ bộ tự sinh truy vấn)
CREATE OR ALTER VIEW [dbo].[vw_EmployeeViolationDetail] AS
SELECT
    v.[Id], v.[CompanyId], v.[IdEmployee], e.[DisplayName] AS [EmployeeName],
    v.[IdViolationType], vt.[Code] AS [ViolationCode], vt.[DisplayName] AS [ViolationTypeName],
    vt.[SeverityLevel], v.[ViolationDate], v.[Description], v.[EvidenceUrl],
    v.[PenaltyAmount], v.[KpiPenaltyPoints], v.[ApprovalStatus], v.[ApprovedBy], v.[ApprovedAt],
    v.[IsDeleted], v.[CreateTime]
FROM [dbo].[EmployeeViolation] v
INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = v.[IdEmployee]
INNER JOIN [dbo].[ViolationType] vt ON vt.[Id] = v.[IdViolationType];
GO

CREATE OR ALTER VIEW [dbo].[vw_EmployeeRewardDetail] AS
SELECT
    r.[Id], r.[CompanyId], r.[IdEmployee], e.[DisplayName] AS [EmployeeName],
    r.[IdRewardType], rt.[Code] AS [RewardCode], rt.[DisplayName] AS [RewardTypeName],
    r.[RewardDate], r.[Reason], r.[BonusAmount], r.[KpiBonusPoints],
    r.[ApprovalStatus], r.[ApprovedBy], r.[ApprovedAt], r.[IsDeleted], r.[CreateTime]
FROM [dbo].[EmployeeReward] r
INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = r.[IdEmployee]
INNER JOIN [dbo].[RewardType] rt ON rt.[Id] = r.[IdRewardType];
GO

CREATE OR ALTER VIEW [dbo].[vw_EmploymentContractDetail] AS
SELECT
    c.[Id], c.[CompanyId], c.[IdEmployee], e.[DisplayName] AS [EmployeeName],
    c.[ContractNumber], c.[ContractType], c.[StartDate], c.[EndDate],
    c.[BaseSalary], c.[InsuranceSalary], c.[ContractStatus], c.[SignedDate],
    c.[RenewalAlertDays], c.[Note],
    DATEDIFF(DAY, CAST(GETDATE() AS DATE), c.[EndDate]) AS [DaysUntilExpiry],
    c.[IsDeleted], c.[CreateTime]
FROM [dbo].[EmploymentContract] c
INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = c.[IdEmployee];
GO

CREATE OR ALTER VIEW [dbo].[vw_EmployeeAssetDetail] AS
SELECT
    a.[Id], a.[CompanyId], a.[IdAsset], ca.[AssetCode], ca.[DisplayName] AS [AssetName], ca.[Category],
    a.[IdEmployee], e.[DisplayName] AS [EmployeeName],
    a.[AssignedDate], a.[ExpectedReturnDate], a.[ReturnedDate], a.[Status], a.[IsDeleted], a.[CreateTime]
FROM [dbo].[EmployeeAssetAssignment] a
INNER JOIN [dbo].[CompanyAsset] ca ON ca.[Id] = a.[IdAsset]
INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = a.[IdEmployee];
GO

CREATE OR ALTER VIEW [dbo].[vw_TrainingEnrollmentDetail] AS
SELECT
    te.[Id], te.[CompanyId], te.[IdCourse], tc.[CourseCode], tc.[DisplayName] AS [CourseName],
    te.[IdEmployee], e.[DisplayName] AS [EmployeeName],
    te.[EnrollmentStatus], te.[Score], te.[CertificateIssued], te.[CompletedAt], te.[IsDeleted], te.[CreateTime]
FROM [dbo].[TrainingEnrollment] te
INNER JOIN [dbo].[TrainingCourse] tc ON tc.[Id] = te.[IdCourse]
INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = te.[IdEmployee];
GO

CREATE OR ALTER VIEW [dbo].[vw_RecruitmentDetail] AS
SELECT
    ca.[Id], ca.[CompanyId], ca.[IdJobPosting], jp.[Title] AS [JobTitle],
    ca.[FullName], ca.[Email], ca.[Phone], ca.[Stage], ca.[InterviewScore], ca.[Note],
    ca.[IsDeleted], ca.[CreateTime]
FROM [dbo].[CandidateApplication] ca
INNER JOIN [dbo].[JobPosting] jp ON jp.[Id] = ca.[IdJobPosting];
GO

CREATE OR ALTER VIEW [dbo].[vw_PerformanceReviewDetail] AS
SELECT
    pr.[Id], pr.[CompanyId], pr.[IdCycle], rc.[CycleName],
    pr.[IdEmployee], e.[DisplayName] AS [EmployeeName],
    pr.[ReviewerId], rv.[DisplayName] AS [ReviewerName],
    pr.[SelfScore], pr.[ManagerScore], pr.[FinalScore], pr.[Summary], pr.[Status],
    pr.[IsDeleted], pr.[CreateTime]
FROM [dbo].[PerformanceReview] pr
INNER JOIN [dbo].[PerformanceReviewCycle] rc ON rc.[Id] = pr.[IdCycle]
INNER JOIN [dbo].[EmployeeInformation] e ON e.[Id] = pr.[IdEmployee]
LEFT JOIN [dbo].[EmployeeInformation] rv ON rv.[Id] = pr.[ReviewerId];
GO

-- 11. Cấp quyền SELECT trên các View mở rộng cho các vai trò SQL Server
GRANT SELECT ON OBJECT::[dbo].[vw_EmployeeViolationDetail]  TO [db_hrm_hr_manager], [db_hrm_dept_manager], [db_hrm_payroll_officer], [db_hrm_auditor];
GRANT SELECT ON OBJECT::[dbo].[vw_EmployeeRewardDetail]     TO [db_hrm_hr_manager], [db_hrm_dept_manager], [db_hrm_payroll_officer], [db_hrm_auditor];
GRANT SELECT ON OBJECT::[dbo].[vw_EmploymentContractDetail] TO [db_hrm_hr_manager], [db_hrm_payroll_officer], [db_hrm_auditor];
GRANT SELECT ON OBJECT::[dbo].[vw_EmployeeAssetDetail]      TO [db_hrm_hr_manager], [db_hrm_dept_manager], [db_hrm_auditor];
GRANT SELECT ON OBJECT::[dbo].[vw_TrainingEnrollmentDetail] TO [db_hrm_hr_manager], [db_hrm_dept_manager], [db_hrm_auditor];
GRANT SELECT ON OBJECT::[dbo].[vw_RecruitmentDetail]        TO [db_hrm_hr_manager], [db_hrm_dept_manager], [db_hrm_auditor];
GRANT SELECT ON OBJECT::[dbo].[vw_PerformanceReviewDetail]  TO [db_hrm_hr_manager], [db_hrm_dept_manager], [db_hrm_auditor];
GRANT SELECT ON OBJECT::[dbo].[InternalAnnouncement]        TO [db_hrm_hr_manager], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];
GRANT SELECT ON OBJECT::[dbo].[HrmAuditLog]                 TO [db_hrm_auditor], [db_hrm_hr_manager];
GO


-- ============================================================================
-- 12. CẬP NHẬT SP TÍNH KPI & LƯƠNG VN TÍCH HỢP VI PHẠM VÀ KHEN THƯỞNG ĐÃ DUYỆT
-- Thêm mới: Tự động cộng điểm/tiền khen thưởng (EmployeeReward) và trừ điểm/tiền phạt vi phạm (EmployeeViolation)
-- đã được phê duyệt (ApprovalStatus = 'Approved') trong khoảng thời gian của kỳ lương @PeriodId.
-- ============================================================================
CREATE OR ALTER PROCEDURE [dbo].[sp_CalculateEmployeeKpiFromTasks]
    @PeriodId     VARCHAR(10),
    @IdEmployee   VARCHAR(12) = NULL,
    @CalculatedBy VARCHAR(12) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @FromDate DATE, @ToDate DATE;
    SELECT @FromDate = [FromDate], @ToDate = [ToDate]
    FROM [dbo].[PayrollPeriod]
    WHERE [PeriodId] = @PeriodId;

    IF @FromDate IS NULL
    BEGIN
        RAISERROR(N'Không tìm thấy kỳ lương [%s] trong bảng PayrollPeriod.', 16, 1, @PeriodId);
        RETURN;
    END

    ;WITH TaskAgg AS (
        SELECT
            e.[Id] AS [IdEmployee],
            COUNT(t.[TaskId]) AS [TotalTasks],
            SUM(CASE WHEN t.[Status] = 'Completed' THEN 1 ELSE 0 END) AS [CompletedTasks],
            SUM(CASE WHEN t.[Status] = 'Completed' AND (t.[DueDate] IS NULL OR t.[CompletedAt] <= t.[DueDate]) THEN 1 ELSE 0 END) AS [OnTimeTasks],
            ISNULL(SUM(CASE WHEN t.[Status] = 'Completed' AND t.[Score10] IS NOT NULL THEN t.[Weight] ELSE 0 END), 0) AS [TotalWeight],
            CASE
                WHEN ISNULL(SUM(CASE WHEN t.[Status] = 'Completed' AND t.[Score10] IS NOT NULL THEN t.[Weight] ELSE 0 END), 0) > 0
                THEN CAST(ROUND(
                    SUM(CASE WHEN t.[Status] = 'Completed' AND t.[Score10] IS NOT NULL THEN t.[Score10] * t.[Weight] ELSE 0 END)
                    / SUM(CASE WHEN t.[Status] = 'Completed' AND t.[Score10] IS NOT NULL THEN t.[Weight] ELSE 0 END)
                , 2) AS DECIMAL(4, 2))
                ELSE CAST(0.00 AS DECIMAL(4, 2))
            END AS [BaseKpiScore10],
            ISNULL(rw.[RewardKpiPts], 0) AS [RewardKpiPts],
            ISNULL(vl.[ViolationKpiPts], 0) AS [ViolationKpiPts],
            ISNULL(c.[KpiBonusBase], 0) AS [KpiBonusBase]
        FROM [dbo].[EmployeeInformation] e
        LEFT JOIN [dbo].[TodoTask] t
            ON t.[AssignedToEmployeeId] = e.[Id]
           AND t.[IsDeleted] = 0
           AND (
                (t.[CompletedAt] IS NOT NULL AND CAST(t.[CompletedAt] AS DATE) BETWEEN @FromDate AND @ToDate)
                OR (t.[DueDate] IS NOT NULL AND CAST(t.[DueDate] AS DATE) BETWEEN @FromDate AND @ToDate)
           )
        OUTER APPLY (
            SELECT SUM(r.[KpiBonusPoints]) AS [RewardKpiPts]
            FROM [dbo].[EmployeeReward] r
            WHERE r.[IdEmployee] = e.[Id] AND r.[IsDeleted] = 0 AND r.[ApprovalStatus] = 'Approved'
              AND r.[RewardDate] BETWEEN @FromDate AND @ToDate
        ) rw
        OUTER APPLY (
            SELECT SUM(v.[KpiPenaltyPoints]) AS [ViolationKpiPts]
            FROM [dbo].[EmployeeViolation] v
            WHERE v.[IdEmployee] = e.[Id] AND v.[IsDeleted] = 0 AND v.[ApprovalStatus] = 'Approved'
              AND v.[ViolationDate] BETWEEN @FromDate AND @ToDate
        ) vl
        OUTER APPLY (
            SELECT TOP 1 ec.[KpiBonusBase]
            FROM [dbo].[EmployeeContract] ec
            WHERE ec.[IdEmployee] = e.[Id]
              AND ec.[IsActive] = 1
              AND ec.[EffectiveFrom] <= @ToDate
              AND (ec.[EffectiveTo] IS NULL OR ec.[EffectiveTo] >= @FromDate)
            ORDER BY ec.[EffectiveFrom] DESC
        ) c
        WHERE e.[IsDeleted] = 0
          AND e.[EmploymentStatus] IN ('Probation', 'Active')
          AND (@IdEmployee IS NULL OR e.[Id] = @IdEmployee)
        GROUP BY e.[Id], c.[KpiBonusBase], rw.[RewardKpiPts], vl.[ViolationKpiPts]
    ),
    Adjusted AS (
        SELECT
            ta.*,
            CAST(
                CASE
                    WHEN (ta.[BaseKpiScore10] + ta.[RewardKpiPts] - ta.[ViolationKpiPts]) > 10.00 THEN 10.00
                    WHEN (ta.[BaseKpiScore10] + ta.[RewardKpiPts] - ta.[ViolationKpiPts]) < 0.00  THEN 0.00
                    ELSE (ta.[BaseKpiScore10] + ta.[RewardKpiPts] - ta.[ViolationKpiPts])
                END
            AS DECIMAL(4, 2)) AS [KpiScore10]
        FROM TaskAgg ta
    ),
    Scored AS (
        SELECT
            ad.*,
            CASE
                WHEN ad.[KpiScore10] >= 9.00 THEN 'A+'
                WHEN ad.[KpiScore10] >= 8.00 THEN 'A'
                WHEN ad.[KpiScore10] >= 6.50 THEN 'B'
                WHEN ad.[KpiScore10] >= 5.00 THEN 'C'
                ELSE 'D'
            END AS [KpiGrade],
            CASE
                WHEN ad.[KpiScore10] >= 9.00 THEN CAST(1.2000 AS DECIMAL(5, 4))
                WHEN ad.[KpiScore10] >= 8.00 THEN CAST(1.0000 AS DECIMAL(5, 4))
                WHEN ad.[KpiScore10] >= 6.50 THEN CAST(0.8000 AS DECIMAL(5, 4))
                WHEN ad.[KpiScore10] >= 5.00 THEN CAST(0.5000 AS DECIMAL(5, 4))
                ELSE CAST(0.0000 AS DECIMAL(5, 4))
            END AS [KpiBonusRate]
        FROM Adjusted ad
    )
    MERGE [dbo].[EmployeeKpiSummary] AS tgt
    USING Scored AS src
    ON tgt.[PeriodId] = @PeriodId AND tgt.[IdEmployee] = src.[IdEmployee]
    WHEN MATCHED THEN
        UPDATE SET
            tgt.[TotalTasks]     = src.[TotalTasks],
            tgt.[CompletedTasks] = src.[CompletedTasks],
            tgt.[OnTimeTasks]    = src.[OnTimeTasks],
            tgt.[TotalWeight]    = src.[TotalWeight],
            tgt.[KpiScore10]     = src.[KpiScore10],
            tgt.[KpiGrade]       = src.[KpiGrade],
            tgt.[KpiBonusRate]   = src.[KpiBonusRate],
            tgt.[KpiBonusAmount] = ROUND(src.[KpiBonusBase] * src.[KpiBonusRate], 0),
            tgt.[CalculatedAt]   = GETDATE(),
            tgt.[CalculatedBy]   = @CalculatedBy
    WHEN NOT MATCHED BY TARGET THEN
        INSERT ([PeriodId], [IdEmployee], [TotalTasks], [CompletedTasks], [OnTimeTasks], [TotalWeight],
                [KpiScore10], [KpiGrade], [KpiBonusRate], [KpiBonusAmount], [CalculatedBy])
        VALUES (@PeriodId, src.[IdEmployee], src.[TotalTasks], src.[CompletedTasks], src.[OnTimeTasks], src.[TotalWeight],
                src.[KpiScore10], src.[KpiGrade], src.[KpiBonusRate], ROUND(src.[KpiBonusBase] * src.[KpiBonusRate], 0), @CalculatedBy);

    SELECT * FROM [dbo].[EmployeeKpiSummary]
    WHERE [PeriodId] = @PeriodId
      AND (@IdEmployee IS NULL OR [IdEmployee] = @IdEmployee);
END
GO

CREATE OR ALTER PROCEDURE [dbo].[sp_CalculateVnPayroll]
    @PeriodId     VARCHAR(10),
    @IdEmployee   VARCHAR(12) = NULL,
    @CalculatedBy VARCHAR(12) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    DECLARE @FromDate DATE, @ToDate DATE, @StdDays DECIMAL(4, 2);
    SELECT @FromDate = [FromDate], @ToDate = [ToDate], @StdDays = [StandardWorkDays]
    FROM [dbo].[PayrollPeriod]
    WHERE [PeriodId] = @PeriodId;

    IF @FromDate IS NULL
    BEGIN
        RAISERROR(N'Không tìm thấy kỳ lương [%s] trong bảng PayrollPeriod.', 16, 1, @PeriodId);
        RETURN;
    END

    DECLARE @ConfigId INT, @BaseRef DECIMAL(18,2), @CapFactor INT, @Reg1Min DECIMAL(18,2),
            @PersonalDed DECIMAL(18,2), @DependentDed DECIMAL(18,2),
            @EmpSI DECIMAL(5,4), @EmpHI DECIMAL(5,4), @EmpUI DECIMAL(5,4),
            @ErSI  DECIMAL(5,4), @ErHI  DECIMAL(5,4), @ErUI  DECIMAL(5,4),
            @OtWk DECIMAL(4,2), @OtWe DECIMAL(4,2), @OtHo DECIMAL(4,2), @NightExtra DECIMAL(4,2), @StdHours DECIMAL(4,2);

    SELECT TOP 1
        @ConfigId     = [ConfigId],
        @BaseRef      = [BaseReferenceSalary],
        @CapFactor    = [SocialHealthCapFactor],
        @Reg1Min      = [Region1MinWage],
        @PersonalDed  = [PersonalDeduction],
        @DependentDed = [DependentDeduction],
        @EmpSI        = [EmpSocialInsRate],
        @EmpHI        = [EmpHealthInsRate],
        @EmpUI        = [EmpUnempInsRate],
        @ErSI         = [ErSocialInsRate],
        @ErHI         = [ErHealthInsRate],
        @ErUI         = [ErUnempInsRate],
        @OtWk         = [OtWeekdayMultiplier],
        @OtWe         = [OtWeekendMultiplier],
        @OtHo         = [OtHolidayMultiplier],
        @NightExtra   = [NightShiftExtraRate],
        @StdHours     = [StandardHoursPerDay]
    FROM [dbo].[VnPayrollConfig]
    WHERE [IsActive] = 1
      AND [EffectiveFrom] <= @ToDate
      AND ([EffectiveTo] IS NULL OR [EffectiveTo] >= @FromDate)
    ORDER BY [EffectiveFrom] DESC;

    IF @ConfigId IS NULL
    BEGIN
        RAISERROR(N'Chưa có cấu hình VnPayrollConfig hiệu lực cho kỳ [%s].', 16, 1, @PeriodId);
        RETURN;
    END

    DECLARE @SiHiCap DECIMAL(18, 2) = @BaseRef * @CapFactor;
    DECLARE @UiCap   DECIMAL(18, 2) = @Reg1Min * @CapFactor;

    ;WITH EmpBase AS (
        SELECT
            e.[Id] AS [IdEmployee],
            e.[DependentCount],
            ISNULL(c.[BaseSalary], 0) AS [BaseSalary],
            ISNULL(c.[InsuranceSalary], 0) AS [ContractInsSalary],
            ISNULL(ts.[TotalWorkDay], ISNULL(al.[SumWorkDay], @StdDays)) AS [TotalWorkDay],
            ISNULL(ts.[OvertimeWeekdayHours], ISNULL(al.[OtWkHours], 0)) AS [OtWkHours],
            ISNULL(ts.[OvertimeWeekendHours], ISNULL(al.[OtWeHours], 0)) AS [OtWeHours],
            ISNULL(ts.[OvertimeHolidayHours], ISNULL(al.[OtHoHours], 0)) AS [OtHoHours],
            ISNULL(ts.[NightShiftHours],      ISNULL(al.[NightHours], 0)) AS [NightHours],
            ISNULL(aw.[TaxableAllow], 0)    AS [TaxableAllow],
            ISNULL(aw.[NonTaxableAllow], 0) AS [NonTaxableAllow],
            ISNULL(kpi.[KpiBonusAmount], 0) AS [KpiBonus],
            ISNULL(rw.[RewardBonus], 0)     AS [RewardBonus],
            ISNULL(vl.[ViolationPenalty], 0) AS [ViolationPenalty]
        FROM [dbo].[EmployeeInformation] e
        OUTER APPLY (
            SELECT TOP 1 ec.[BaseSalary], ec.[InsuranceSalary]
            FROM [dbo].[EmployeeContract] ec
            WHERE ec.[IdEmployee] = e.[Id] AND ec.[IsActive] = 1
              AND ec.[EffectiveFrom] <= @ToDate AND (ec.[EffectiveTo] IS NULL OR ec.[EffectiveTo] >= @FromDate)
            ORDER BY ec.[EffectiveFrom] DESC
        ) c
        OUTER APPLY (
            SELECT TOP 1 t.[TotalWorkDay], t.[OvertimeWeekdayHours], t.[OvertimeWeekendHours], t.[OvertimeHolidayHours], t.[NightShiftHours]
            FROM [dbo].[Timesheet] t
            WHERE t.[IdEmployee] = e.[Id] AND ISNULL(t.[IsDeleted], 0) = 0 AND t.[Date] BETWEEN @FromDate AND @ToDate
            ORDER BY t.[Date] DESC
        ) ts
        OUTER APPLY (
            SELECT
                SUM(a.[WorkDayEarned]) AS [SumWorkDay],
                SUM(CASE WHEN a.[OvertimeType] = 'Weekday' THEN a.[OvertimeHours] ELSE 0 END) AS [OtWkHours],
                SUM(CASE WHEN a.[OvertimeType] = 'Weekend' THEN a.[OvertimeHours] ELSE 0 END) AS [OtWeHours],
                SUM(CASE WHEN a.[OvertimeType] = 'Holiday' THEN a.[OvertimeHours] ELSE 0 END) AS [OtHoHours],
                SUM(a.[NightHours]) AS [NightHours]
            FROM [dbo].[AttendanceLog] a
            WHERE a.[IdEmployee] = e.[Id] AND a.[WorkDate] BETWEEN @FromDate AND @ToDate
        ) al
        OUTER APPLY (
            SELECT
                SUM(CASE WHEN ea.[IsTaxable] = 1 THEN ea.[Amount] ELSE 0 END) AS [TaxableAllow],
                SUM(CASE WHEN ea.[IsTaxable] = 0 THEN ea.[Amount] ELSE 0 END) AS [NonTaxableAllow]
            FROM [dbo].[EmployeeAllowance] ea
            WHERE ea.[IdEmployee] = e.[Id] AND ea.[IsDeleted] = 0
              AND ea.[EffectiveFrom] <= @ToDate AND (ea.[EffectiveTo] IS NULL OR ea.[EffectiveTo] >= @FromDate)
        ) aw
        OUTER APPLY (
            SELECT SUM(r.[BonusAmount]) AS [RewardBonus]
            FROM [dbo].[EmployeeReward] r
            WHERE r.[IdEmployee] = e.[Id] AND r.[IsDeleted] = 0 AND r.[ApprovalStatus] = 'Approved'
              AND r.[RewardDate] BETWEEN @FromDate AND @ToDate
        ) rw
        OUTER APPLY (
            SELECT SUM(v.[PenaltyAmount]) AS [ViolationPenalty]
            FROM [dbo].[EmployeeViolation] v
            WHERE v.[IdEmployee] = e.[Id] AND v.[IsDeleted] = 0 AND v.[ApprovalStatus] = 'Approved'
              AND v.[ViolationDate] BETWEEN @FromDate AND @ToDate
        ) vl
        LEFT JOIN [dbo].[EmployeeKpiSummary] kpi
            ON kpi.[PeriodId] = @PeriodId AND kpi.[IdEmployee] = e.[Id]
        WHERE e.[IsDeleted] = 0
          AND e.[EmploymentStatus] IN ('Probation', 'Active')
          AND (@IdEmployee IS NULL OR e.[Id] = @IdEmployee)
    ),
    Calc1 AS (
        SELECT
            eb.*,
            CASE WHEN @StdDays > 0 THEN ROUND(eb.[BaseSalary] * eb.[TotalWorkDay] / @StdDays, 0) ELSE 0 END AS [ActualBasePay],
            CASE WHEN @StdDays > 0 AND @StdHours > 0
                 THEN ROUND((eb.[BaseSalary] / (@StdDays * @StdHours)) * (
                        eb.[OtWkHours] * @OtWk + eb.[OtWeHours] * @OtWe + eb.[OtHoHours] * @OtHo + eb.[NightHours] * @NightExtra
                      ), 0)
                 ELSE 0 END AS [OvertimePay],
            CASE WHEN eb.[ContractInsSalary] > @SiHiCap THEN @SiHiCap ELSE eb.[ContractInsSalary] END AS [SiHiBase],
            CASE WHEN eb.[ContractInsSalary] > @UiCap   THEN @UiCap   ELSE eb.[ContractInsSalary] END AS [UiBase]
        FROM EmpBase eb
    ),
    Calc2 AS (
        SELECT
            c1.*,
            (c1.[ActualBasePay] + c1.[OvertimePay] + c1.[TaxableAllow] + c1.[NonTaxableAllow] + c1.[KpiBonus] + c1.[RewardBonus]) AS [GrossSalary],
            ROUND(c1.[SiHiBase] * @EmpSI, 0) AS [EmpSocialIns],
            ROUND(c1.[SiHiBase] * @EmpHI, 0) AS [EmpHealthIns],
            ROUND(c1.[UiBase]   * @EmpUI, 0) AS [EmpUnempIns],
            ROUND(c1.[SiHiBase] * @ErSI,  0) AS [ErSocialIns],
            ROUND(c1.[SiHiBase] * @ErHI,  0) AS [ErHealthIns],
            ROUND(c1.[UiBase]   * @ErUI,  0) AS [ErUnempIns],
            @PersonalDed AS [PersonalDedAmt],
            (@DependentDed * c1.[DependentCount]) AS [DependentDedAmt]
        FROM Calc1 c1
    ),
    Calc3 AS (
        SELECT
            c2.*,
            CASE
                WHEN (c2.[ActualBasePay] + c2.[TaxableAllow] + c2.[KpiBonus] + c2.[RewardBonus]
                      - (c2.[EmpSocialIns] + c2.[EmpHealthIns] + c2.[EmpUnempIns])
                      - c2.[PersonalDedAmt] - c2.[DependentDedAmt]) > 0
                THEN (c2.[ActualBasePay] + c2.[TaxableAllow] + c2.[KpiBonus] + c2.[RewardBonus]
                      - (c2.[EmpSocialIns] + c2.[EmpHealthIns] + c2.[EmpUnempIns])
                      - c2.[PersonalDedAmt] - c2.[DependentDedAmt])
                ELSE CAST(0 AS DECIMAL(18, 2))
            END AS [TaxableIncome]
        FROM Calc2 c2
    ),
    CalcFinal AS (
        SELECT
            c3.*,
            ISNULL(ROUND(c3.[TaxableIncome] * tb.[TaxRate] - tb.[QuickDeduction], 0), 0) AS [PIT]
        FROM Calc3 c3
        OUTER APPLY (
            SELECT TOP 1 b.[TaxRate], b.[QuickDeduction]
            FROM [dbo].[VnPitTaxBracket] b
            WHERE b.[ConfigId] = @ConfigId
              AND c3.[TaxableIncome] > b.[FromAmount]
              AND (b.[ToAmount] IS NULL OR c3.[TaxableIncome] <= b.[ToAmount])
            ORDER BY b.[BracketNo] ASC
        ) tb
    )
    MERGE [dbo].[Pay] AS tgt
    USING (
        SELECT
            LEFT(REPLACE(@PeriodId, '-', '') + '_' + [IdEmployee], 20) AS [PayId],
            *
        FROM CalcFinal
    ) AS src
    ON tgt.[Id] = src.[PayId]
    WHEN MATCHED THEN
        UPDATE SET
            tgt.[PeriodId]                = @PeriodId,
            tgt.[BaseSalary]              = src.[BaseSalary],
            tgt.[InsuranceSalary]         = src.[SiHiBase],
            tgt.[TotalWorkDay]            = src.[TotalWorkDay],
            tgt.[ActualBasePay]           = src.[ActualBasePay],
            tgt.[OvertimePay]             = src.[OvertimePay],
            tgt.[Allowance]               = src.[TaxableAllow],
            tgt.[NonTaxableAllowance]     = src.[NonTaxableAllow],
            tgt.[Bonus]                   = src.[RewardBonus],
            tgt.[KpiBonus]                = src.[KpiBonus],
            tgt.[GrossSalary]             = src.[GrossSalary],
            tgt.[SocialInsurance]         = src.[EmpSocialIns],
            tgt.[HealthInsurance]         = src.[EmpHealthIns],
            tgt.[UnemploymentInsurance]   = src.[EmpUnempIns],
            tgt.[EmployerSocialInsurance] = src.[ErSocialIns],
            tgt.[EmployerHealthInsurance] = src.[ErHealthIns],
            tgt.[EmployerUnemploymentIns] = src.[ErUnempIns],
            tgt.[PersonalDeduction]       = src.[PersonalDedAmt],
            tgt.[DependentDeduction]      = src.[DependentDedAmt],
            tgt.[TaxableIncome]           = src.[TaxableIncome],
            tgt.[PIT]                     = src.[PIT],
            tgt.[OtherDeduction]          = src.[ViolationPenalty],
            tgt.[NetSalary]               = src.[GrossSalary] - src.[EmpSocialIns] - src.[EmpHealthIns] - src.[EmpUnempIns] - src.[PIT] - src.[ViolationPenalty],
            tgt.[PayrollStatus]           = 'Calculated',
            tgt.[Date]                    = @ToDate,
            tgt.[UpdateBy]                = @CalculatedBy
    WHEN NOT MATCHED BY TARGET THEN
        INSERT (
            [Id], [PeriodId], [IdEmployee], [BaseSalary], [InsuranceSalary], [TotalWorkDay],
            [ActualBasePay], [OvertimePay], [Allowance], [NonTaxableAllowance], [Bonus], [KpiBonus],
            [GrossSalary], [SocialInsurance], [HealthInsurance], [UnemploymentInsurance],
            [EmployerSocialInsurance], [EmployerHealthInsurance], [EmployerUnemploymentIns],
            [PersonalDeduction], [DependentDeduction], [TaxableIncome], [PIT], [OtherDeduction],
            [NetSalary], [PayrollStatus], [Date], [UpdateBy], [IsDeleted]
        )
        VALUES (
            src.[PayId], @PeriodId, src.[IdEmployee], src.[BaseSalary], src.[SiHiBase], src.[TotalWorkDay],
            src.[ActualBasePay], src.[OvertimePay], src.[TaxableAllow], src.[NonTaxableAllow], src.[RewardBonus], src.[KpiBonus],
            src.[GrossSalary], src.[EmpSocialIns], src.[EmpHealthIns], src.[EmpUnempIns],
            src.[ErSocialIns], src.[ErHealthIns], src.[ErUnempIns],
            src.[PersonalDedAmt], src.[DependentDedAmt], src.[TaxableIncome], src.[PIT], src.[ViolationPenalty],
            src.[GrossSalary] - src.[EmpSocialIns] - src.[EmpHealthIns] - src.[EmpUnempIns] - src.[PIT] - src.[ViolationPenalty],
            'Calculated', @ToDate, @CalculatedBy, 0
        );

    UPDATE [dbo].[PayrollPeriod]
    SET [Status] = 'Calculated'
    WHERE [PeriodId] = @PeriodId AND [Status] = 'Draft';

    SELECT * FROM [dbo].[Pay]
    WHERE [PeriodId] = @PeriodId
      AND (@IdEmployee IS NULL OR [IdEmployee] = @IdEmployee);
END
GO

-- Mở lại thực thi nếu khối nâng cấp [EmployeeAddress] đã dừng script do bảng cũ còn dữ liệu.

/* ============================================================================
 * BỔ SUNG ĐỢT 2 (A1 - A6): BẰNG CHỨNG & KHIẾU NẠI VI PHẠM, ĐƠN TỪ CHẤM CÔNG MỞ RỘNG,
 * KHÓA KỲ CÔNG, CHẾ ĐỘ CÔNG, PHÉP NĂM, QUAN HỆ GIA ĐÌNH, NGÂN HÀNG, GIẤY TỜ HẸN NỘP, THỬ VIỆC
 * (Đa công ty qua CompanyId, hỗ trợ xóa mềm IsDeleted, idempotent 100%)
 * ============================================================================ */

-- A1.1. Bảng bằng chứng vi phạm (đính kèm ảnh/tài liệu/biên bản)
IF OBJECT_ID(N'[dbo].[EmployeeViolationEvidence]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeViolationEvidence] (
        [Id]           INT            IDENTITY(1,1) NOT NULL,
        [CompanyId]    VARCHAR(50)    NOT NULL CONSTRAINT [DF_EmpViolEvid_Company] DEFAULT ('CMP_A'),
        [ViolationId]  INT            NOT NULL,
        [FileName]     NVARCHAR(255)  NOT NULL,
        [FileUrl]      NVARCHAR(500)  NOT NULL,
        [FileType]     VARCHAR(50)    NULL,
        [Description]  NVARCHAR(500)  NULL,
        [UploadedBy]   VARCHAR(50)    NULL,
        [CreateTime]   DATETIME2(0)   NOT NULL CONSTRAINT [DF_EmpViolEvid_CreateTime] DEFAULT (SYSDATETIME()),
        [UpdateBy]     VARCHAR(50)    NULL,
        [UpdateTime]   DATETIME2(0)   NULL,
        [IsDeleted]    BIT            NOT NULL CONSTRAINT [DF_EmpViolEvid_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_EmployeeViolationEvidence] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_EmployeeViolationEvidence_Violation] FOREIGN KEY ([ViolationId]) REFERENCES [dbo].[EmployeeViolation]([Id])
    );
    CREATE INDEX [IX_EmployeeViolationEvidence_Company_Viol] ON [dbo].[EmployeeViolationEvidence]([CompanyId], [ViolationId]);
END
GO

-- A1.2. Bảng khiếu nại vi phạm (quy trình: Submitted -> UnderReview -> Approved/Rejected)
IF OBJECT_ID(N'[dbo].[EmployeeViolationAppeal]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeViolationAppeal] (
        [Id]                    INT            IDENTITY(1,1) NOT NULL,
        [CompanyId]             VARCHAR(50)    NOT NULL CONSTRAINT [DF_EmpViolAppeal_Company] DEFAULT ('CMP_A'),
        [ViolationId]           INT            NOT NULL,
        [IdEmployee]            VARCHAR(12)    NOT NULL,
        [AppealReason]          NVARCHAR(1000) NOT NULL,
        [EvidenceUrl]           NVARCHAR(500)  NULL,
        [Status]                VARCHAR(20)    NOT NULL CONSTRAINT [DF_EmpViolAppeal_Status] DEFAULT ('Submitted')
                                CONSTRAINT [CK_EmpViolAppeal_Status] CHECK ([Status] IN ('Submitted', 'UnderReview', 'Approved', 'Rejected')),
        [ReviewedBy]            VARCHAR(50)    NULL,
        [ReviewedAt]            DATETIME2(0)   NULL,
        [ResolutionNote]        NVARCHAR(1000) NULL,
        [AdjustedPenaltyAmount] DECIMAL(18, 2) NULL,
        [AdjustedKpiPoints]     DECIMAL(5, 2)  NULL,
        [CreateTime]            DATETIME2(0)   NOT NULL CONSTRAINT [DF_EmpViolAppeal_CreateTime] DEFAULT (SYSDATETIME()),
        [UpdateBy]              VARCHAR(50)    NULL,
        [UpdateTime]            DATETIME2(0)   NULL,
        [IsDeleted]             BIT            NOT NULL CONSTRAINT [DF_EmpViolAppeal_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_EmployeeViolationAppeal] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_EmployeeViolationAppeal_Violation] FOREIGN KEY ([ViolationId]) REFERENCES [dbo].[EmployeeViolation]([Id]),
        CONSTRAINT [FK_EmployeeViolationAppeal_Employee]  FOREIGN KEY ([IdEmployee])  REFERENCES [dbo].[EmployeeInformation]([Id])
    );
    CREATE INDEX [IX_EmployeeViolationAppeal_Company_Viol] ON [dbo].[EmployeeViolationAppeal]([CompanyId], [ViolationId], [Status]);
END
GO

-- A3. Bảng kỳ công (mở / khóa / đóng — khi đã khóa hoặc đóng sẽ chặn ghi chấm công & đơn từ)
IF OBJECT_ID(N'[dbo].[AttendancePeriod]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AttendancePeriod] (
        [Id]           VARCHAR(20)    NOT NULL,
        [CompanyId]    VARCHAR(50)    NOT NULL CONSTRAINT [DF_AttPeriod_Company] DEFAULT ('CMP_A'),
        [PeriodName]   NVARCHAR(100)  NOT NULL,
        [PeriodYear]   INT            NOT NULL,
        [PeriodMonth]  INT            NOT NULL CONSTRAINT [CK_AttPeriod_Month] CHECK ([PeriodMonth] BETWEEN 1 AND 12),
        [FromDate]     DATE           NOT NULL,
        [ToDate]       DATE           NOT NULL,
        [Status]       VARCHAR(20)    NOT NULL CONSTRAINT [DF_AttPeriod_Status] DEFAULT ('Open')
                       CONSTRAINT [CK_AttPeriod_Status] CHECK ([Status] IN ('Open', 'Locked', 'Closed')),
        [LockedBy]     VARCHAR(50)    NULL,
        [LockedAt]     DATETIME2(0)   NULL,
        [LockNote]     NVARCHAR(500)  NULL,
        [CreateTime]   DATETIME2(0)   NOT NULL CONSTRAINT [DF_AttPeriod_CreateTime] DEFAULT (SYSDATETIME()),
        [UpdateBy]     VARCHAR(50)    NULL,
        [UpdateTime]   DATETIME2(0)   NULL,
        [IsDeleted]    BIT            NOT NULL CONSTRAINT [DF_AttPeriod_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_AttendancePeriod] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
    CREATE INDEX [IX_AttendancePeriod_Company_Date] ON [dbo].[AttendancePeriod]([CompanyId], [FromDate], [ToDate], [Status]);
END
GO

-- A2. Bảng đơn từ chấm công hợp nhất mở rộng (đi muộn, về sớm, WFH/Online, công tác, xác nhận công, nghỉ luân phiên, nghỉ việc, tạm hoãn...)
IF OBJECT_ID(N'[dbo].[AttendanceRequest]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[AttendanceRequest] (
        [Id]            BIGINT         IDENTITY(1,1) NOT NULL,
        [CompanyId]     VARCHAR(50)    NOT NULL CONSTRAINT [DF_AttReq_Company] DEFAULT ('CMP_A'),
        [IdEmployee]    VARCHAR(12)    NOT NULL,
        [RequestType]   VARCHAR(30)    NOT NULL
                        CONSTRAINT [CK_AttReq_Type] CHECK ([RequestType] IN (
                            'LATE_ARRIVAL', 'EARLY_LEAVE', 'ONLINE_WFH', 'BUSINESS_TRIP',
                            'ATTENDANCE_CONFIRM', 'ROTATIONAL_LEAVE', 'RESIGNATION', 'WORK_SUSPENSION',
                            'LEAVE', 'OVERTIME'
                        )),
        [LeaveTypeId]   VARCHAR(10)    NULL,
        [FromDateTime]  DATETIME2(0)   NOT NULL,
        [ToDateTime]    DATETIME2(0)   NOT NULL,
        [DurationHours] DECIMAL(6, 2)  NOT NULL CONSTRAINT [DF_AttReq_Duration] DEFAULT (0),
        [TotalDays]     DECIMAL(5, 2)  NOT NULL CONSTRAINT [DF_AttReq_TotalDays] DEFAULT (0),
        [Location]      NVARCHAR(200)  NULL,
        [Reason]        NVARCHAR(500)  NOT NULL,
        [AttachmentUrl] NVARCHAR(500)  NULL,
        [Status]        VARCHAR(20)    NOT NULL CONSTRAINT [DF_AttReq_Status] DEFAULT ('Pending')
                        CONSTRAINT [CK_AttReq_Status] CHECK ([Status] IN ('Pending', 'Approved', 'Rejected', 'Cancelled')),
        [ApprovedBy]    VARCHAR(12)    NULL,
        [ApprovedAt]    DATETIME2(0)   NULL,
        [ApprovalNote]  NVARCHAR(500)  NULL,
        [PeriodId]      VARCHAR(20)    NULL,
        [CreateTime]    DATETIME2(0)   NOT NULL CONSTRAINT [DF_AttReq_CreateTime] DEFAULT (SYSDATETIME()),
        [UpdateBy]      VARCHAR(50)    NULL,
        [UpdateTime]    DATETIME2(0)   NULL,
        [IsDeleted]     BIT            NOT NULL CONSTRAINT [DF_AttReq_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_AttendanceRequest] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_AttendanceRequest_Employee]  FOREIGN KEY ([IdEmployee])  REFERENCES [dbo].[EmployeeInformation]([Id]),
        CONSTRAINT [FK_AttendanceRequest_LeaveType] FOREIGN KEY ([LeaveTypeId]) REFERENCES [dbo].[LeaveType]([LeaveTypeId]),
        CONSTRAINT [FK_AttendanceRequest_Period]    FOREIGN KEY ([PeriodId])    REFERENCES [dbo].[AttendancePeriod]([Id])
    );
    CREATE INDEX [IX_AttendanceRequest_Company_Emp] ON [dbo].[AttendanceRequest]([CompanyId], [IdEmployee], [RequestType], [Status]);
END
GO

-- A4.1. Bảng chế độ công theo công ty
IF OBJECT_ID(N'[dbo].[WorkRegime]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[WorkRegime] (
        [Id]                       VARCHAR(20)   NOT NULL,
        [CompanyId]                VARCHAR(50)   NOT NULL CONSTRAINT [DF_WorkRegime_Company] DEFAULT ('CMP_A'),
        [RegimeCode]               VARCHAR(30)   NOT NULL,
        [DisplayName]              NVARCHAR(150) NOT NULL,
        [StandardHoursPerDay]      DECIMAL(4, 2) NOT NULL CONSTRAINT [DF_WorkRegime_Hours] DEFAULT (8.00),
        [StandardDaysPerMonth]     DECIMAL(5, 2) NOT NULL CONSTRAINT [DF_WorkRegime_Days]  DEFAULT (22.00),
        [AllowedLateMinutes]       INT           NOT NULL CONSTRAINT [DF_WorkRegime_Late]  DEFAULT (0),
        [AllowedEarlyLeaveMinutes] INT           NOT NULL CONSTRAINT [DF_WorkRegime_Early] DEFAULT (0),
        [WorkDaysOfWeek]           VARCHAR(30)   NOT NULL CONSTRAINT [DF_WorkRegime_Week]  DEFAULT ('Mon,Tue,Wed,Thu,Fri'),
        [Description]              NVARCHAR(500) NULL,
        [IsDefault]                BIT           NOT NULL CONSTRAINT [DF_WorkRegime_Default] DEFAULT (0),
        [CreateTime]               DATETIME2(0)  NOT NULL CONSTRAINT [DF_WorkRegime_CreateTime] DEFAULT (SYSDATETIME()),
        [UpdateBy]                 VARCHAR(50)   NULL,
        [UpdateTime]               DATETIME2(0)  NULL,
        [IsDeleted]                BIT           NOT NULL CONSTRAINT [DF_WorkRegime_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_WorkRegime] PRIMARY KEY CLUSTERED ([Id] ASC)
    );
    CREATE INDEX [IX_WorkRegime_Company] ON [dbo].[WorkRegime]([CompanyId], [RegimeCode]);
END
GO

-- A4.2. Bảng gán chế độ công cho từng nhân viên theo hiệu lực thời gian
IF OBJECT_ID(N'[dbo].[EmployeeWorkRegime]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeWorkRegime] (
        [Id]            INT           IDENTITY(1,1) NOT NULL,
        [CompanyId]     VARCHAR(50)   NOT NULL CONSTRAINT [DF_EmpWorkRegime_Company] DEFAULT ('CMP_A'),
        [IdEmployee]    VARCHAR(12)   NOT NULL,
        [WorkRegimeId]  VARCHAR(20)   NOT NULL,
        [EffectiveFrom] DATE          NOT NULL,
        [EffectiveTo]   DATE          NULL,
        [Note]          NVARCHAR(300) NULL,
        [CreateTime]    DATETIME2(0)  NOT NULL CONSTRAINT [DF_EmpWorkRegime_CreateTime] DEFAULT (SYSDATETIME()),
        [UpdateBy]      VARCHAR(50)   NULL,
        [UpdateTime]    DATETIME2(0)  NULL,
        [IsDeleted]     BIT           NOT NULL CONSTRAINT [DF_EmpWorkRegime_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_EmployeeWorkRegime] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_EmployeeWorkRegime_Employee] FOREIGN KEY ([IdEmployee])   REFERENCES [dbo].[EmployeeInformation]([Id]),
        CONSTRAINT [FK_EmployeeWorkRegime_Regime]   FOREIGN KEY ([WorkRegimeId]) REFERENCES [dbo].[WorkRegime]([Id])
    );
    CREATE INDEX [IX_EmployeeWorkRegime_Company_Emp] ON [dbo].[EmployeeWorkRegime]([CompanyId], [IdEmployee], [EffectiveFrom]);
END
GO

-- A5. Bảng số dư phép năm theo nhân viên & năm (tự động cập nhật khi duyệt đơn nghỉ phép)
IF OBJECT_ID(N'[dbo].[EmployeeLeaveBalance]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeLeaveBalance] (
        [Id]              INT           IDENTITY(1,1) NOT NULL,
        [CompanyId]       VARCHAR(50)   NOT NULL CONSTRAINT [DF_EmpLeaveBal_Company] DEFAULT ('CMP_A'),
        [IdEmployee]      VARCHAR(12)   NOT NULL,
        [LeaveTypeId]     VARCHAR(10)   NOT NULL,
        [LeaveYear]       INT           NOT NULL,
        [EntitlementDays] DECIMAL(5, 2) NOT NULL CONSTRAINT [DF_EmpLeaveBal_Ent] DEFAULT (12.00),
        [CarriedOverDays] DECIMAL(5, 2) NOT NULL CONSTRAINT [DF_EmpLeaveBal_Carry] DEFAULT (0.00),
        [UsedDays]        DECIMAL(5, 2) NOT NULL CONSTRAINT [DF_EmpLeaveBal_Used] DEFAULT (0.00),
        [RemainingDays]   DECIMAL(5, 2) NOT NULL CONSTRAINT [DF_EmpLeaveBal_Rem] DEFAULT (12.00),
        [Note]            NVARCHAR(300) NULL,
        [CreateTime]      DATETIME2(0)  NOT NULL CONSTRAINT [DF_EmpLeaveBal_CreateTime] DEFAULT (SYSDATETIME()),
        [UpdateBy]        VARCHAR(50)   NULL,
        [UpdateTime]      DATETIME2(0)  NULL,
        [IsDeleted]       BIT           NOT NULL CONSTRAINT [DF_EmpLeaveBal_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_EmployeeLeaveBalance] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_EmployeeLeaveBalance_Employee]  FOREIGN KEY ([IdEmployee])  REFERENCES [dbo].[EmployeeInformation]([Id]),
        CONSTRAINT [FK_EmployeeLeaveBalance_LeaveType] FOREIGN KEY ([LeaveTypeId]) REFERENCES [dbo].[LeaveType]([LeaveTypeId]),
        CONSTRAINT [UQ_EmployeeLeaveBalance_EmpYear]   UNIQUE ([CompanyId], [IdEmployee], [LeaveTypeId], [LeaveYear])
    );
END
GO

-- A6.1. Bảng quan hệ gia đình / người phụ thuộc / liên hệ khẩn cấp của nhân sự
IF OBJECT_ID(N'[dbo].[EmployeeFamily]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeFamily] (
        [Id]                 INT           IDENTITY(1,1) NOT NULL,
        [CompanyId]          VARCHAR(50)   NOT NULL CONSTRAINT [DF_EmpFamily_Company] DEFAULT ('CMP_A'),
        [IdEmployee]         VARCHAR(12)   NOT NULL,
        [FullName]           NVARCHAR(100) NOT NULL,
        [Relationship]       VARCHAR(30)   NOT NULL,
        [DateOfBirth]        DATE          NULL,
        [Phone]              VARCHAR(20)   NULL,
        [CitizenId]          VARCHAR(20)   NULL,
        [Occupation]         NVARCHAR(100) NULL,
        [IsDependent]        BIT           NOT NULL CONSTRAINT [DF_EmpFamily_Dep] DEFAULT (0),
        [IsEmergencyContact] BIT           NOT NULL CONSTRAINT [DF_EmpFamily_Emerg] DEFAULT (0),
        [Address]            NVARCHAR(250) NULL,
        [CreateTime]         DATETIME2(0)  NOT NULL CONSTRAINT [DF_EmpFamily_CreateTime] DEFAULT (SYSDATETIME()),
        [UpdateBy]           VARCHAR(50)   NULL,
        [UpdateTime]         DATETIME2(0)  NULL,
        [IsDeleted]          BIT           NOT NULL CONSTRAINT [DF_EmpFamily_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_EmployeeFamily] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_EmployeeFamily_Employee] FOREIGN KEY ([IdEmployee]) REFERENCES [dbo].[EmployeeInformation]([Id])
    );
    CREATE INDEX [IX_EmployeeFamily_Company_Emp] ON [dbo].[EmployeeFamily]([CompanyId], [IdEmployee]);
END
GO

-- A6.2. Bảng tài khoản ngân hàng nhân sự (hỗ trợ nhiều tài khoản & tài khoản nhận lương chính)
IF OBJECT_ID(N'[dbo].[EmployeeBankAccount]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeBankAccount] (
        [Id]                INT           IDENTITY(1,1) NOT NULL,
        [CompanyId]         VARCHAR(50)   NOT NULL CONSTRAINT [DF_EmpBank_Company] DEFAULT ('CMP_A'),
        [IdEmployee]        VARCHAR(12)   NOT NULL,
        [BankName]          NVARCHAR(120) NOT NULL,
        [BankCode]          VARCHAR(30)   NULL,
        [BranchName]        NVARCHAR(120) NULL,
        [AccountNumber]     VARCHAR(40)   NOT NULL,
        [AccountHolderName] NVARCHAR(120) NOT NULL,
        [IsPrimary]         BIT           NOT NULL CONSTRAINT [DF_EmpBank_Primary] DEFAULT (0),
        [Note]              NVARCHAR(300) NULL,
        [CreateTime]        DATETIME2(0)  NOT NULL CONSTRAINT [DF_EmpBank_CreateTime] DEFAULT (SYSDATETIME()),
        [UpdateBy]          VARCHAR(50)   NULL,
        [UpdateTime]        DATETIME2(0)  NULL,
        [IsDeleted]         BIT           NOT NULL CONSTRAINT [DF_EmpBank_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_EmployeeBankAccount] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_EmployeeBankAccount_Employee] FOREIGN KEY ([IdEmployee]) REFERENCES [dbo].[EmployeeInformation]([Id])
    );
    CREATE INDEX [IX_EmployeeBankAccount_Company_Emp] ON [dbo].[EmployeeBankAccount]([CompanyId], [IdEmployee]);
END
GO

-- A6.3. Bảng hồ sơ giấy tờ hẹn nộp & cảnh báo quá hạn
IF OBJECT_ID(N'[dbo].[EmployeeRequiredDocument]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeRequiredDocument] (
        [Id]            INT           IDENTITY(1,1) NOT NULL,
        [CompanyId]     VARCHAR(50)   NOT NULL CONSTRAINT [DF_EmpReqDoc_Company] DEFAULT ('CMP_A'),
        [IdEmployee]    VARCHAR(12)   NOT NULL,
        [DocumentType]  VARCHAR(50)   NOT NULL,
        [DocumentName]  NVARCHAR(150) NOT NULL,
        [IsMandatory]   BIT           NOT NULL CONSTRAINT [DF_EmpReqDoc_Mand] DEFAULT (1),
        [DueDate]       DATE          NOT NULL,
        [SubmittedDate] DATE          NULL,
        [Status]        VARCHAR(20)   NOT NULL CONSTRAINT [DF_EmpReqDoc_Status] DEFAULT ('Pending')
                        CONSTRAINT [CK_EmpReqDoc_Status] CHECK ([Status] IN ('Pending', 'Submitted', 'Verified', 'Overdue', 'Waived')),
        [FileUrl]       NVARCHAR(500) NULL,
        [VerifiedBy]    VARCHAR(50)   NULL,
        [Note]          NVARCHAR(500) NULL,
        [CreateTime]    DATETIME2(0)  NOT NULL CONSTRAINT [DF_EmpReqDoc_CreateTime] DEFAULT (SYSDATETIME()),
        [UpdateBy]      VARCHAR(50)   NULL,
        [UpdateTime]    DATETIME2(0)  NULL,
        [IsDeleted]     BIT           NOT NULL CONSTRAINT [DF_EmpReqDoc_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_EmployeeRequiredDocument] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_EmployeeRequiredDocument_Employee] FOREIGN KEY ([IdEmployee]) REFERENCES [dbo].[EmployeeInformation]([Id])
    );
    CREATE INDEX [IX_EmployeeRequiredDocument_Company_Due] ON [dbo].[EmployeeRequiredDocument]([CompanyId], [Status], [DueDate]);
END
GO

-- A6.4. Bảng đánh giá thử việc nhân sự
IF OBJECT_ID(N'[dbo].[EmployeeProbationEvaluation]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeProbationEvaluation] (
        [Id]                 INT            IDENTITY(1,1) NOT NULL,
        [CompanyId]          VARCHAR(50)    NOT NULL CONSTRAINT [DF_EmpProb_Company] DEFAULT ('CMP_A'),
        [IdEmployee]         VARCHAR(12)    NOT NULL,
        [EvaluatorId]        VARCHAR(12)    NOT NULL,
        [ProbationStartDate] DATE           NOT NULL,
        [ProbationEndDate]   DATE           NOT NULL,
        [EvaluationDate]     DATE           NOT NULL,
        [SkillScore]         DECIMAL(5, 2)  NOT NULL CONSTRAINT [DF_EmpProb_Skill] DEFAULT (0),
        [AttitudeScore]      DECIMAL(5, 2)  NOT NULL CONSTRAINT [DF_EmpProb_Att] DEFAULT (0),
        [CultureFitScore]    DECIMAL(5, 2)  NOT NULL CONSTRAINT [DF_EmpProb_Cult] DEFAULT (0),
        [OverallScore]       DECIMAL(5, 2)  NOT NULL CONSTRAINT [DF_EmpProb_Over] DEFAULT (0),
        [Result]             VARCHAR(20)    NOT NULL CONSTRAINT [DF_EmpProb_Res] DEFAULT ('Pending')
                             CONSTRAINT [CK_EmpProb_Res] CHECK ([Result] IN ('Pending', 'Passed', 'Extended', 'Failed')),
        [Comments]           NVARCHAR(1000) NULL,
        [ApprovedBy]         VARCHAR(50)    NULL,
        [ApprovedAt]         DATETIME2(0)   NULL,
        [CreateTime]         DATETIME2(0)   NOT NULL CONSTRAINT [DF_EmpProb_CreateTime] DEFAULT (SYSDATETIME()),
        [UpdateBy]           VARCHAR(50)    NULL,
        [UpdateTime]         DATETIME2(0)   NULL,
        [IsDeleted]          BIT            NOT NULL CONSTRAINT [DF_EmpProb_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_EmployeeProbationEvaluation] PRIMARY KEY CLUSTERED ([Id] ASC),
        CONSTRAINT [FK_EmployeeProbationEvaluation_Employee]  FOREIGN KEY ([IdEmployee])  REFERENCES [dbo].[EmployeeInformation]([Id]),
        CONSTRAINT [FK_EmployeeProbationEvaluation_Evaluator] FOREIGN KEY ([EvaluatorId]) REFERENCES [dbo].[EmployeeInformation]([Id])
    );
    CREATE INDEX [IX_EmployeeProbationEvaluation_Company_Emp] ON [dbo].[EmployeeProbationEvaluation]([CompanyId], [IdEmployee], [Result]);
END
GO

-- ============================================================================
-- VIEWS MÔ HÌNH ĐỌC (READ MODELS) CHO CÁC BẢNG MỚI (A1 - A6)
-- ============================================================================
CREATE OR ALTER VIEW [dbo].[vw_EmployeeViolationEvidenceDetail] AS
SELECT e.*, v.[IdEmployee], emp.[DisplayName] AS [EmployeeName], v.[ViolationDate]
FROM [dbo].[EmployeeViolationEvidence] e
INNER JOIN [dbo].[EmployeeViolation] v ON v.[Id] = e.[ViolationId]
INNER JOIN [dbo].[EmployeeInformation] emp ON emp.[Id] = v.[IdEmployee]
WHERE e.[IsDeleted] = 0;
GO

CREATE OR ALTER VIEW [dbo].[vw_EmployeeViolationAppealDetail] AS
SELECT a.*, emp.[DisplayName] AS [EmployeeName], v.[ViolationDate], v.[PenaltyAmount] AS [OriginalPenaltyAmount], v.[KpiPenaltyPoints] AS [OriginalKpiPenaltyPoints]
FROM [dbo].[EmployeeViolationAppeal] a
INNER JOIN [dbo].[EmployeeViolation] v ON v.[Id] = a.[ViolationId]
INNER JOIN [dbo].[EmployeeInformation] emp ON emp.[Id] = a.[IdEmployee]
WHERE a.[IsDeleted] = 0;
GO

CREATE OR ALTER VIEW [dbo].[vw_AttendanceRequestDetail] AS
SELECT r.*, emp.[DisplayName] AS [EmployeeName], emp.[IdDepartment], lt.[DisplayName] AS [LeaveTypeName]
FROM [dbo].[AttendanceRequest] r
INNER JOIN [dbo].[EmployeeInformation] emp ON emp.[Id] = r.[IdEmployee]
LEFT JOIN [dbo].[LeaveType] lt ON lt.[LeaveTypeId] = r.[LeaveTypeId]
WHERE r.[IsDeleted] = 0;
GO

CREATE OR ALTER VIEW [dbo].[vw_AttendancePeriodDetail] AS
SELECT p.*
FROM [dbo].[AttendancePeriod] p
WHERE p.[IsDeleted] = 0;
GO

CREATE OR ALTER VIEW [dbo].[vw_EmployeeWorkRegimeDetail] AS
SELECT er.*, emp.[DisplayName] AS [EmployeeName], wr.[RegimeCode], wr.[DisplayName] AS [RegimeName], wr.[StandardHoursPerDay], wr.[StandardDaysPerMonth]
FROM [dbo].[EmployeeWorkRegime] er
INNER JOIN [dbo].[EmployeeInformation] emp ON emp.[Id] = er.[IdEmployee]
INNER JOIN [dbo].[WorkRegime] wr ON wr.[Id] = er.[WorkRegimeId]
WHERE er.[IsDeleted] = 0;
GO

CREATE OR ALTER VIEW [dbo].[vw_EmployeeLeaveBalanceDetail] AS
SELECT lb.*, emp.[DisplayName] AS [EmployeeName], lt.[DisplayName] AS [LeaveTypeName]
FROM [dbo].[EmployeeLeaveBalance] lb
INNER JOIN [dbo].[EmployeeInformation] emp ON emp.[Id] = lb.[IdEmployee]
INNER JOIN [dbo].[LeaveType] lt ON lt.[LeaveTypeId] = lb.[LeaveTypeId]
WHERE lb.[IsDeleted] = 0;
GO

CREATE OR ALTER VIEW [dbo].[vw_EmployeeFamilyDetail] AS
SELECT f.*, emp.[DisplayName] AS [EmployeeName]
FROM [dbo].[EmployeeFamily] f
INNER JOIN [dbo].[EmployeeInformation] emp ON emp.[Id] = f.[IdEmployee]
WHERE f.[IsDeleted] = 0;
GO

CREATE OR ALTER VIEW [dbo].[vw_EmployeeBankAccountDetail] AS
SELECT b.*, emp.[DisplayName] AS [EmployeeName]
FROM [dbo].[EmployeeBankAccount] b
INNER JOIN [dbo].[EmployeeInformation] emp ON emp.[Id] = b.[IdEmployee]
WHERE b.[IsDeleted] = 0;
GO

CREATE OR ALTER VIEW [dbo].[vw_EmployeeRequiredDocumentDetail] AS
SELECT d.*, emp.[DisplayName] AS [EmployeeName],
       CAST(CASE WHEN d.[SubmittedDate] IS NULL AND d.[Status] NOT IN ('Verified', 'Waived') AND d.[DueDate] < CAST(GETDATE() AS DATE) THEN 1 ELSE 0 END AS BIT) AS [IsOverdue]
FROM [dbo].[EmployeeRequiredDocument] d
INNER JOIN [dbo].[EmployeeInformation] emp ON emp.[Id] = d.[IdEmployee]
WHERE d.[IsDeleted] = 0;
GO

CREATE OR ALTER VIEW [dbo].[vw_EmployeeProbationEvaluationDetail] AS
SELECT pe.*, emp.[DisplayName] AS [EmployeeName], ev.[DisplayName] AS [EvaluatorName]
FROM [dbo].[EmployeeProbationEvaluation] pe
INNER JOIN [dbo].[EmployeeInformation] emp ON emp.[Id] = pe.[IdEmployee]
INNER JOIN [dbo].[EmployeeInformation] ev  ON ev.[Id]  = pe.[EvaluatorId]
WHERE pe.[IsDeleted] = 0;
GO

-- ============================================================================
-- PHÂN QUYỀN 7 SQL SERVER ROLES CHO CÁC BẢNG & VIEW MỚI (A1 - A6)
-- ============================================================================
GRANT SELECT, INSERT, UPDATE, DELETE ON [dbo].[EmployeeViolationEvidence]   TO [db_hrm_sysadmin], [db_hrm_hr_manager];
GRANT SELECT, INSERT                 ON [dbo].[EmployeeViolationEvidence]   TO [db_hrm_dept_manager], [db_hrm_team_lead];
GRANT SELECT                         ON [dbo].[EmployeeViolationEvidence]   TO [db_hrm_employee], [db_hrm_auditor], [db_hrm_payroll_officer];

GRANT SELECT, INSERT, UPDATE, DELETE ON [dbo].[EmployeeViolationAppeal]     TO [db_hrm_sysadmin], [db_hrm_hr_manager];
GRANT SELECT, INSERT, UPDATE         ON [dbo].[EmployeeViolationAppeal]     TO [db_hrm_dept_manager], [db_hrm_employee];
GRANT SELECT                         ON [dbo].[EmployeeViolationAppeal]     TO [db_hrm_team_lead], [db_hrm_auditor], [db_hrm_payroll_officer];

GRANT SELECT, INSERT, UPDATE, DELETE ON [dbo].[AttendancePeriod]            TO [db_hrm_sysadmin], [db_hrm_hr_manager], [db_hrm_payroll_officer];
GRANT SELECT                         ON [dbo].[AttendancePeriod]            TO [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];

GRANT SELECT, INSERT, UPDATE, DELETE ON [dbo].[AttendanceRequest]           TO [db_hrm_sysadmin], [db_hrm_hr_manager];
GRANT SELECT, INSERT, UPDATE         ON [dbo].[AttendanceRequest]           TO [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee];
GRANT SELECT                         ON [dbo].[AttendanceRequest]           TO [db_hrm_payroll_officer], [db_hrm_auditor];

GRANT SELECT, INSERT, UPDATE, DELETE ON [dbo].[WorkRegime]                  TO [db_hrm_sysadmin], [db_hrm_hr_manager];
GRANT SELECT                         ON [dbo].[WorkRegime]                  TO [db_hrm_payroll_officer], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];

GRANT SELECT, INSERT, UPDATE, DELETE ON [dbo].[EmployeeWorkRegime]          TO [db_hrm_sysadmin], [db_hrm_hr_manager];
GRANT SELECT                         ON [dbo].[EmployeeWorkRegime]          TO [db_hrm_payroll_officer], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];

GRANT SELECT, INSERT, UPDATE, DELETE ON [dbo].[EmployeeLeaveBalance]        TO [db_hrm_sysadmin], [db_hrm_hr_manager], [db_hrm_payroll_officer];
GRANT SELECT                         ON [dbo].[EmployeeLeaveBalance]        TO [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];

GRANT SELECT, INSERT, UPDATE, DELETE ON [dbo].[EmployeeFamily]              TO [db_hrm_sysadmin], [db_hrm_hr_manager];
GRANT SELECT, INSERT, UPDATE         ON [dbo].[EmployeeFamily]              TO [db_hrm_employee];
GRANT SELECT                         ON [dbo].[EmployeeFamily]              TO [db_hrm_payroll_officer], [db_hrm_dept_manager], [db_hrm_auditor];

GRANT SELECT, INSERT, UPDATE, DELETE ON [dbo].[EmployeeBankAccount]         TO [db_hrm_sysadmin], [db_hrm_hr_manager], [db_hrm_payroll_officer];
GRANT SELECT                         ON [dbo].[EmployeeBankAccount]         TO [db_hrm_employee], [db_hrm_auditor];

GRANT SELECT, INSERT, UPDATE, DELETE ON [dbo].[EmployeeRequiredDocument]    TO [db_hrm_sysadmin], [db_hrm_hr_manager];
GRANT SELECT, INSERT                 ON [dbo].[EmployeeRequiredDocument]    TO [db_hrm_employee];
GRANT SELECT                         ON [dbo].[EmployeeRequiredDocument]    TO [db_hrm_dept_manager], [db_hrm_auditor];

GRANT SELECT, INSERT, UPDATE, DELETE ON [dbo].[EmployeeProbationEvaluation] TO [db_hrm_sysadmin], [db_hrm_hr_manager];
GRANT SELECT, INSERT, UPDATE         ON [dbo].[EmployeeProbationEvaluation] TO [db_hrm_dept_manager], [db_hrm_team_lead];
GRANT SELECT                         ON [dbo].[EmployeeProbationEvaluation] TO [db_hrm_employee], [db_hrm_auditor];

GRANT SELECT ON [dbo].[vw_EmployeeViolationEvidenceDetail]   TO [db_hrm_sysadmin], [db_hrm_hr_manager], [db_hrm_payroll_officer], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];
GRANT SELECT ON [dbo].[vw_EmployeeViolationAppealDetail]     TO [db_hrm_sysadmin], [db_hrm_hr_manager], [db_hrm_payroll_officer], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];
GRANT SELECT ON [dbo].[vw_AttendanceRequestDetail]           TO [db_hrm_sysadmin], [db_hrm_hr_manager], [db_hrm_payroll_officer], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];
GRANT SELECT ON [dbo].[vw_AttendancePeriodDetail]            TO [db_hrm_sysadmin], [db_hrm_hr_manager], [db_hrm_payroll_officer], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];
GRANT SELECT ON [dbo].[vw_EmployeeWorkRegimeDetail]          TO [db_hrm_sysadmin], [db_hrm_hr_manager], [db_hrm_payroll_officer], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];
GRANT SELECT ON [dbo].[vw_EmployeeLeaveBalanceDetail]        TO [db_hrm_sysadmin], [db_hrm_hr_manager], [db_hrm_payroll_officer], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];
GRANT SELECT ON [dbo].[vw_EmployeeFamilyDetail]              TO [db_hrm_sysadmin], [db_hrm_hr_manager], [db_hrm_payroll_officer], [db_hrm_dept_manager], [db_hrm_employee], [db_hrm_auditor];
GRANT SELECT ON [dbo].[vw_EmployeeBankAccountDetail]         TO [db_hrm_sysadmin], [db_hrm_hr_manager], [db_hrm_payroll_officer], [db_hrm_employee], [db_hrm_auditor];
GRANT SELECT ON [dbo].[vw_EmployeeRequiredDocumentDetail]    TO [db_hrm_sysadmin], [db_hrm_hr_manager], [db_hrm_dept_manager], [db_hrm_employee], [db_hrm_auditor];
GRANT SELECT ON [dbo].[vw_EmployeeProbationEvaluationDetail] TO [db_hrm_sysadmin], [db_hrm_hr_manager], [db_hrm_dept_manager], [db_hrm_team_lead], [db_hrm_employee], [db_hrm_auditor];
GO

SET NOEXEC OFF;
GO
