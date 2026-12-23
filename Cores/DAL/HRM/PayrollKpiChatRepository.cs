// Thêm mới: Repository tầng DAL cho phân hệ 4 (Tính lương chuẩn VN & KPI theo To-do Task) và phân hệ 5 (Nhắn tin nội bộ).
using System.Data;
using DTO.HRM;

namespace DAL.HRM
{
    // ========================== PHÂN HỆ 4: LƯƠNG VN & KPI ==========================

    public interface In_PayrollKpiRepository
    {
        Task<List<PayrollPeriodDto>> GetPeriodsAsync(CancellationToken ct = default);
        Task CreatePeriodAsync(PayrollPeriodDto request, CancellationToken ct = default);
        Task<List<EmployeeKpiDetailDto>> CalculateKpiFromTasksAsync(string periodId, string? employeeId, string? calculatedBy, CancellationToken ct = default);
        Task<List<EmployeeKpiDetailDto>> GetKpiDetailsAsync(string periodId, string? employeeId = null, CancellationToken ct = default);
        Task<List<PayrollSummaryDto>> CalculateVnPayrollAsync(string periodId, string? employeeId, string? calculatedBy, CancellationToken ct = default);
        Task<List<PayrollSummaryDto>> GetPayrollSummariesAsync(string periodId, string? employeeId = null, CancellationToken ct = default);
    }

    public sealed class PayrollKpiRepository : In_PayrollKpiRepository
    {
        private readonly In_HrmDbContext _db;

        public PayrollKpiRepository(In_HrmDbContext db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
        }

        public async Task<List<PayrollPeriodDto>> GetPeriodsAsync(CancellationToken ct = default)
        {
            const string sql = "SELECT [PeriodId], [YearNum], [MonthNum], [FromDate], [ToDate], [StandardWorkDays], [Status] FROM [dbo].[PayrollPeriod] ORDER BY [YearNum] DESC, [MonthNum] DESC;";
            DataTable dt = await _db.HrmDb.GetDataTableAsync(sql, null, ct).ConfigureAwait(false);
            List<PayrollPeriodDto> list = new(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new PayrollPeriodDto
                {
                    PeriodId = HrmDataMapper.GetString(r, "PeriodId"),
                    YearNum = HrmDataMapper.GetShort(r, "YearNum"),
                    MonthNum = HrmDataMapper.GetByte(r, "MonthNum"),
                    FromDate = HrmDataMapper.GetDateTime(r, "FromDate"),
                    ToDate = HrmDataMapper.GetDateTime(r, "ToDate"),
                    StandardWorkDays = HrmDataMapper.GetDecimal(r, "StandardWorkDays"),
                    Status = HrmDataMapper.GetString(r, "Status")
                });
            }
            return list;
        }

        public async Task CreatePeriodAsync(PayrollPeriodDto request, CancellationToken ct = default)
        {
            const string sql = @"
INSERT INTO [dbo].[PayrollPeriod] ([PeriodId], [YearNum], [MonthNum], [FromDate], [ToDate], [StandardWorkDays], [Status])
VALUES (@PeriodId, @YearNum, @MonthNum, @FromDate, @ToDate, @StandardWorkDays, 'Draft');";

            await _db.HrmDb.ExecuteNonQueryAsync(sql, new
            {
                request.PeriodId,
                request.YearNum,
                request.MonthNum,
                FromDate = request.FromDate.Date,
                ToDate = request.ToDate.Date,
                request.StandardWorkDays
            }, ct: ct).ConfigureAwait(false);
        }

        public async Task<List<EmployeeKpiDetailDto>> CalculateKpiFromTasksAsync(string periodId, string? employeeId, string? calculatedBy, CancellationToken ct = default)
        {
            const string execSql = "EXEC [dbo].[sp_CalculateEmployeeKpiFromTasks] @PeriodId = @PeriodId, @IdEmployee = @IdEmployee, @CalculatedBy = @CalculatedBy;";
            await _db.HrmDb.ExecuteNonQueryAsync(execSql, new { PeriodId = periodId, IdEmployee = employeeId, CalculatedBy = calculatedBy }, ct: ct).ConfigureAwait(false);
            return await GetKpiDetailsAsync(periodId, employeeId, ct).ConfigureAwait(false);
        }

        public async Task<List<EmployeeKpiDetailDto>> GetKpiDetailsAsync(string periodId, string? employeeId = null, CancellationToken ct = default)
        {
            const string sql = @"
SELECT * FROM [dbo].[vw_EmployeeKpiDetail]
WHERE [PeriodId] = @PeriodId AND (@IdEmployee IS NULL OR [IdEmployee] = @IdEmployee)
ORDER BY [KpiScore10] DESC, [IdEmployee] ASC;";

            DataTable dt = await _db.HrmDb.GetDataTableAsync(sql, new { PeriodId = periodId, IdEmployee = employeeId }, ct: ct).ConfigureAwait(false);
            List<EmployeeKpiDetailDto> list = new(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new EmployeeKpiDetailDto
                {
                    KpiSummaryId = HrmDataMapper.GetLong(r, "KpiSummaryId"),
                    PeriodId = HrmDataMapper.GetString(r, "PeriodId"),
                    YearNum = HrmDataMapper.GetShort(r, "YearNum"),
                    MonthNum = HrmDataMapper.GetByte(r, "MonthNum"),
                    IdEmployee = HrmDataMapper.GetString(r, "IdEmployee"),
                    EmployeeName = HrmDataMapper.GetString(r, "EmployeeName"),
                    DepartmentName = HrmDataMapper.GetNullableString(r, "DepartmentName"),
                    TotalTasks = HrmDataMapper.GetInt(r, "TotalTasks"),
                    CompletedTasks = HrmDataMapper.GetInt(r, "CompletedTasks"),
                    OnTimeTasks = HrmDataMapper.GetInt(r, "OnTimeTasks"),
                    TotalWeight = HrmDataMapper.GetDecimal(r, "TotalWeight"),
                    KpiScore10 = HrmDataMapper.GetDecimal(r, "KpiScore10"),
                    KpiStar5 = HrmDataMapper.GetDecimal(r, "KpiStar5"),
                    KpiGrade = HrmDataMapper.GetNullableString(r, "KpiGrade"),
                    KpiBonusRate = HrmDataMapper.GetDecimal(r, "KpiBonusRate"),
                    KpiBonusAmount = HrmDataMapper.GetDecimal(r, "KpiBonusAmount"),
                    CalculatedAt = HrmDataMapper.GetDateTime(r, "CalculatedAt")
                });
            }
            return list;
        }

        public async Task<List<PayrollSummaryDto>> CalculateVnPayrollAsync(string periodId, string? employeeId, string? calculatedBy, CancellationToken ct = default)
        {
            const string execSql = "EXEC [dbo].[sp_CalculateVnPayroll] @PeriodId = @PeriodId, @IdEmployee = @IdEmployee, @CalculatedBy = @CalculatedBy;";
            await _db.HrmDb.ExecuteNonQueryAsync(execSql, new { PeriodId = periodId, IdEmployee = employeeId, CalculatedBy = calculatedBy }, ct: ct).ConfigureAwait(false);
            return await GetPayrollSummariesAsync(periodId, employeeId, ct).ConfigureAwait(false);
        }

        public async Task<List<PayrollSummaryDto>> GetPayrollSummariesAsync(string periodId, string? employeeId = null, CancellationToken ct = default)
        {
            const string sql = @"
SELECT * FROM [dbo].[vw_PayrollSummary]
WHERE [PeriodId] = @PeriodId AND (@IdEmployee IS NULL OR [IdEmployee] = @IdEmployee)
ORDER BY [IdEmployee] ASC;";

            DataTable dt = await _db.HrmDb.GetDataTableAsync(sql, new { PeriodId = periodId, IdEmployee = employeeId }, ct: ct).ConfigureAwait(false);
            List<PayrollSummaryDto> list = new(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new PayrollSummaryDto
                {
                    PayId = HrmDataMapper.GetString(r, "PayId"),
                    PeriodId = HrmDataMapper.GetNullableString(r, "PeriodId"),
                    IdEmployee = HrmDataMapper.GetString(r, "IdEmployee"),
                    EmployeeName = HrmDataMapper.GetString(r, "EmployeeName"),
                    DepartmentName = HrmDataMapper.GetNullableString(r, "DepartmentName"),
                    PositionName = HrmDataMapper.GetNullableString(r, "PositionName"),
                    BaseSalary = HrmDataMapper.GetDecimal(r, "BaseSalary"),
                    InsuranceSalary = HrmDataMapper.GetDecimal(r, "InsuranceSalary"),
                    TotalWorkDay = HrmDataMapper.GetDecimal(r, "TotalWorkDay"),
                    ActualBasePay = HrmDataMapper.GetDecimal(r, "ActualBasePay"),
                    OvertimePay = HrmDataMapper.GetDecimal(r, "OvertimePay"),
                    Allowance = HrmDataMapper.GetDecimal(r, "Allowance"),
                    NonTaxableAllowance = HrmDataMapper.GetDecimal(r, "NonTaxableAllowance"),
                    Bonus = HrmDataMapper.GetDecimal(r, "Bonus"),
                    KpiBonus = HrmDataMapper.GetDecimal(r, "KpiBonus"),
                    KpiScore10 = HrmDataMapper.GetNullableDecimal(r, "KpiScore10"),
                    KpiStar5 = HrmDataMapper.GetNullableDecimal(r, "KpiStar5"),
                    KpiGrade = HrmDataMapper.GetNullableString(r, "KpiGrade"),
                    GrossSalary = HrmDataMapper.GetDecimal(r, "GrossSalary"),
                    SocialInsurance = HrmDataMapper.GetDecimal(r, "SocialInsurance"),
                    HealthInsurance = HrmDataMapper.GetDecimal(r, "HealthInsurance"),
                    UnemploymentInsurance = HrmDataMapper.GetDecimal(r, "UnemploymentInsurance"),
                    PersonalDeduction = HrmDataMapper.GetDecimal(r, "PersonalDeduction"),
                    DependentDeduction = HrmDataMapper.GetDecimal(r, "DependentDeduction"),
                    TaxableIncome = HrmDataMapper.GetDecimal(r, "TaxableIncome"),
                    PIT = HrmDataMapper.GetDecimal(r, "PIT"),
                    NetSalary = HrmDataMapper.GetDecimal(r, "NetSalary"),
                    PayrollStatus = HrmDataMapper.GetString(r, "PayrollStatus")
                });
            }
            return list;
        }
    }

    // ========================== PHÂN HỆ 5: NHẮN TIN NỘI BỘ ==========================

    public interface In_ChatRepository
    {
        Task<List<ChatConversationDto>> GetEmployeeConversationsAsync(string employeeId, CancellationToken ct = default);
        Task<Guid> CreateConversationAsync(CreateConversationRequestDto request, CancellationToken ct = default);
        Task<List<ChatMessageDto>> GetMessagesAsync(Guid conversationId, int limit = 50, CancellationToken ct = default);
        Task<long> SendMessageAsync(Guid conversationId, SendMessageRequestDto request, CancellationToken ct = default);
        Task MarkMessageReadAsync(Guid conversationId, MarkMessageReadRequestDto request, CancellationToken ct = default);
    }

    public sealed class ChatRepository : In_ChatRepository
    {
        private readonly In_HrmDbContext _db;

        public ChatRepository(In_HrmDbContext db)
        {
            _db = db ?? throw new ArgumentNullException(nameof(db));
        }

        public async Task<List<ChatConversationDto>> GetEmployeeConversationsAsync(string employeeId, CancellationToken ct = default)
        {
            const string sql = @"
SELECT c.[ConversationId], c.[ConversationType], c.[Title], c.[IdDepartment], c.[TaskId], c.[CreatedBy], c.[CreateTime], c.[IsArchived]
FROM [dbo].[ChatConversation] c
INNER JOIN [dbo].[ChatParticipant] p ON p.[ConversationId] = c.[ConversationId]
WHERE p.[IdEmployee] = @IdEmployee AND p.[LeftAt] IS NULL AND c.[IsArchived] = 0
ORDER BY c.[CreateTime] DESC;";

            DataTable dt = await _db.HrmDb.GetDataTableAsync(sql, new { IdEmployee = employeeId }, ct: ct).ConfigureAwait(false);
            List<ChatConversationDto> list = new(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new ChatConversationDto
                {
                    ConversationId = HrmDataMapper.GetGuid(r, "ConversationId"),
                    ConversationType = HrmDataMapper.GetString(r, "ConversationType"),
                    Title = HrmDataMapper.GetNullableString(r, "Title"),
                    IdDepartment = HrmDataMapper.GetNullableString(r, "IdDepartment"),
                    TaskId = HrmDataMapper.GetNullableGuid(r, "TaskId"),
                    CreatedBy = HrmDataMapper.GetString(r, "CreatedBy"),
                    CreateTime = HrmDataMapper.GetDateTime(r, "CreateTime"),
                    IsArchived = HrmDataMapper.GetBool(r, "IsArchived")
                });
            }
            return list;
        }

        public async Task<Guid> CreateConversationAsync(CreateConversationRequestDto request, CancellationToken ct = default)
        {
            Guid conversationId = Guid.NewGuid();
            await _db.HrmDb.ExecuteInTransactionAsync(async tx =>
            {
                const string convSql = @"
INSERT INTO [dbo].[ChatConversation] ([ConversationId], [ConversationType], [Title], [IdDepartment], [TaskId], [CreatedBy])
VALUES (@ConversationId, @ConversationType, @Title, @IdDepartment, @TaskId, @CreatedBy);";

                await tx.ExecuteNonQueryAsync(convSql, new
                {
                    ConversationId = conversationId,
                    request.ConversationType,
                    request.Title,
                    request.IdDepartment,
                    request.TaskId,
                    request.CreatedBy
                }, ct: ct).ConfigureAwait(false);

                HashSet<string> members = new(StringComparer.OrdinalIgnoreCase) { request.CreatedBy };
                foreach (string memberId in request.ParticipantEmployeeIds)
                {
                    if (!string.IsNullOrWhiteSpace(memberId)) members.Add(memberId.Trim());
                }

                const string partSql = @"
INSERT INTO [dbo].[ChatParticipant] ([ConversationId], [IdEmployee], [MemberRole])
VALUES (@ConversationId, @IdEmployee, @MemberRole);";

                foreach (string empId in members)
                {
                    string role = string.Equals(empId, request.CreatedBy, StringComparison.OrdinalIgnoreCase) ? "Owner" : "Member";
                    await tx.ExecuteNonQueryAsync(partSql, new { ConversationId = conversationId, IdEmployee = empId, MemberRole = role }, ct: ct).ConfigureAwait(false);
                }
            }, ct: ct).ConfigureAwait(false);

            return conversationId;
        }

        public async Task<List<ChatMessageDto>> GetMessagesAsync(Guid conversationId, int limit = 50, CancellationToken ct = default)
        {
            int safeLimit = Math.Clamp(limit, 1, 200);
            string sql = $@"
SELECT TOP ({safeLimit}) * FROM [dbo].[vw_ChatMessageDetail]
WHERE [ConversationId] = @ConversationId
ORDER BY [SentAt] DESC, [MessageId] DESC;";

            DataTable dt = await _db.HrmDb.GetDataTableAsync(sql, new { ConversationId = conversationId }, ct: ct).ConfigureAwait(false);
            List<ChatMessageDto> list = new(dt.Rows.Count);
            foreach (DataRow r in dt.Rows)
            {
                list.Add(new ChatMessageDto
                {
                    MessageId = HrmDataMapper.GetLong(r, "MessageId"),
                    ConversationId = HrmDataMapper.GetGuid(r, "ConversationId"),
                    ConversationType = HrmDataMapper.GetString(r, "ConversationType"),
                    ConversationTitle = HrmDataMapper.GetNullableString(r, "ConversationTitle"),
                    SenderEmployeeId = HrmDataMapper.GetString(r, "SenderEmployeeId"),
                    SenderName = HrmDataMapper.GetString(r, "SenderName"),
                    MessageType = HrmDataMapper.GetString(r, "MessageType"),
                    Content = HrmDataMapper.GetNullableString(r, "Content"),
                    ReplyToMessageId = HrmDataMapper.GetNullableLong(r, "ReplyToMessageId"),
                    IsEdited = HrmDataMapper.GetBool(r, "IsEdited"),
                    IsRecalled = HrmDataMapper.GetBool(r, "IsRecalled"),
                    SentAt = HrmDataMapper.GetDateTime(r, "SentAt"),
                    AttachmentCount = HrmDataMapper.GetInt(r, "AttachmentCount"),
                    AttachmentNames = HrmDataMapper.GetNullableString(r, "AttachmentNames"),
                    LastMessageAt = HrmDataMapper.GetNullableDateTime(r, "LastMessageAt")
                });
            }
            return list;
        }

        public async Task<long> SendMessageAsync(Guid conversationId, SendMessageRequestDto request, CancellationToken ct = default)
        {
            const string sql = @"
INSERT INTO [dbo].[ChatMessage] ([ConversationId], [SenderEmployeeId], [MessageType], [Content], [ReplyToMessageId])
OUTPUT INSERTED.[MessageId]
VALUES (@ConversationId, @SenderEmployeeId, @MessageType, @Content, @ReplyToMessageId);";

            return await _db.HrmDb.ExecuteScalarAsync<long>(sql, new
            {
                ConversationId = conversationId,
                request.SenderEmployeeId,
                request.MessageType,
                request.Content,
                request.ReplyToMessageId
            }, ct: ct).ConfigureAwait(false);
        }

        public async Task MarkMessageReadAsync(Guid conversationId, MarkMessageReadRequestDto request, CancellationToken ct = default)
        {
            await _db.HrmDb.ExecuteInTransactionAsync(async tx =>
            {
                const string readSql = @"
IF NOT EXISTS (SELECT 1 FROM [dbo].[ChatMessageRead] WHERE [MessageId] = @MessageId AND [IdEmployee] = @IdEmployee)
    INSERT INTO [dbo].[ChatMessageRead] ([MessageId], [IdEmployee]) VALUES (@MessageId, @IdEmployee);";

                await tx.ExecuteNonQueryAsync(readSql, new { request.MessageId, request.IdEmployee }, ct: ct).ConfigureAwait(false);

                const string partSql = @"
UPDATE [dbo].[ChatParticipant]
SET [LastReadMessageId] = @MessageId
WHERE [ConversationId] = @ConversationId AND [IdEmployee] = @IdEmployee;";

                await tx.ExecuteNonQueryAsync(partSql, new { ConversationId = conversationId, request.IdEmployee, request.MessageId }, ct: ct).ConfigureAwait(false);
            }, ct: ct).ConfigureAwait(false);
        }
    }
}
