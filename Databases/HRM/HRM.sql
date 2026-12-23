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

-- Thêm mới: Bảng [EmployeeAddress] tách địa chỉ có cấu trúc (Thường trú, Tạm trú, Quê quán) theo đơn vị hành chính Việt Nam.
IF OBJECT_ID(N'[dbo].[EmployeeAddress]', N'U') IS NULL
BEGIN
    CREATE TABLE [dbo].[EmployeeAddress] (
        [AddressId]     INT           IDENTITY(1,1) NOT NULL,
        [IdEmployee]    VARCHAR(12)   NOT NULL,
        [AddressType]   VARCHAR(20)   NOT NULL, -- Permanent (Thường trú), Temporary (Tạm trú), Hometown (Quê quán)
        [Province]      NVARCHAR(100) NULL,     -- Tỉnh / Thành phố
        [District]      NVARCHAR(100) NULL,     -- Quận / Huyện
        [Ward]          NVARCHAR(100) NULL,     -- Phường / Xã
        [StreetAddress] NVARCHAR(250) NOT NULL, -- Số nhà, tên đường
        [IsPrimary]     BIT           NOT NULL CONSTRAINT [DF_EmpAddress_IsPrimary] DEFAULT (0),
        [CreateTime]    DATETIME      NOT NULL CONSTRAINT [DF_EmpAddress_CreateTime] DEFAULT (GETDATE()),
        [UpdateTime]    DATETIME      NULL,
        [UpdateBy]      VARCHAR(12)   NULL,
        [IsDeleted]     BIT           NOT NULL CONSTRAINT [DF_EmpAddress_IsDeleted] DEFAULT (0),
        CONSTRAINT [PK_EmployeeAddress] PRIMARY KEY CLUSTERED ([AddressId] ASC),
        CONSTRAINT [FK_EmployeeAddress_Employee] FOREIGN KEY ([IdEmployee]) REFERENCES [dbo].[EmployeeInformation] ([Id]),
        CONSTRAINT [CK_EmployeeAddress_Type] CHECK ([AddressType] IN ('Permanent', 'Temporary', 'Hometown'))
    );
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

-- Thêm mới: Bảng [WorkShift] cấu hình chi tiết giờ vào/ra, giờ nghỉ giữa ca, phút cho phép đi muộn/về sớm,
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
        [BreakStartTime]      TIME(0)       NULL,     -- Giờ bắt đầu nghỉ giữa ca (vd: 12:00:00)
        [BreakEndTime]        TIME(0)       NULL,     -- Giờ kết thúc nghỉ giữa ca (vd: 13:30:00)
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

-- 5.1. Loại ca & Ca làm việc mẫu
MERGE [dbo].[ShiftType] AS tgt
USING (VALUES
    ('ST_HC',  N'Ca hành chính', N'Làm việc giờ hành chính ban ngày'),
    ('ST_S',   N'Ca sáng',       N'Ca sản xuất / vận hành buổi sáng'),
    ('ST_C',   N'Ca chiều',      N'Ca sản xuất / vận hành buổi chiều'),
    ('ST_D',   N'Ca đêm',        N'Ca làm việc ban đêm (22:00 - 06:00, hưởng +30%)'),
    ('ST_GAY', N'Ca gãy',        N'Ca chia làm 2 khung giờ trong ngày')
) AS src ([ShiftTypeId], [DisplayName], [Description])
ON tgt.[ShiftTypeId] = src.[ShiftTypeId]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([ShiftTypeId], [DisplayName], [Description]) VALUES (src.[ShiftTypeId], src.[DisplayName], src.[Description]);
GO

MERGE [dbo].[WorkShift] AS tgt
USING (VALUES
    ('SHF_HC', 'ST_HC', 'HC-01', N'Hành chính 08:00 - 17:30', CAST('08:00:00' AS TIME), CAST('17:30:00' AS TIME), CAST('12:00:00' AS TIME), CAST('13:30:00' AS TIME), 8.00, 1.00, 10, 5, 0, 0.0000),
    ('SHF_S1', 'ST_S',  'CA-S1', N'Ca sáng 06:00 - 14:00',    CAST('06:00:00' AS TIME), CAST('14:00:00' AS TIME), NULL,                     NULL,                     8.00, 1.00, 10, 5, 0, 0.0000),
    ('SHF_C1', 'ST_C',  'CA-C1', N'Ca chiều 14:00 - 22:00',   CAST('14:00:00' AS TIME), CAST('22:00:00' AS TIME), NULL,                     NULL,                     8.00, 1.00, 10, 5, 0, 0.0000),
    ('SHF_D1', 'ST_D',  'CA-D1', N'Ca đêm 22:00 - 06:00',     CAST('22:00:00' AS TIME), CAST('06:00:00' AS TIME), NULL,                     NULL,                     8.00, 1.00, 10, 5, 1, 0.3000)
) AS src ([ShiftId], [ShiftTypeId], [ShiftCode], [DisplayName], [StartTime], [EndTime], [BreakStartTime], [BreakEndTime], [StandardHours], [WorkDayCredit], [GraceLateMinutes], [GraceEarlyMinutes], [IsOvernight], [NightShiftBonusRate])
ON tgt.[ShiftId] = src.[ShiftId]
WHEN NOT MATCHED BY TARGET THEN
    INSERT ([ShiftId], [ShiftTypeId], [ShiftCode], [DisplayName], [StartTime], [EndTime], [BreakStartTime], [BreakEndTime], [StandardHours], [WorkDayCredit], [GraceLateMinutes], [GraceEarlyMinutes], [IsOvernight], [NightShiftBonusRate])
    VALUES (src.[ShiftId], src.[ShiftTypeId], src.[ShiftCode], src.[DisplayName], src.[StartTime], src.[EndTime], src.[BreakStartTime], src.[BreakEndTime], src.[StandardHours], src.[WorkDayCredit], src.[GraceLateMinutes], src.[GraceEarlyMinutes], src.[IsOvernight], src.[NightShiftBonusRate]);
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
        [LastMessageAt]    DATETIME         NULL,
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
