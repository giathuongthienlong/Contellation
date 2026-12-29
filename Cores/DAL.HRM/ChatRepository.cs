using DAL.AccessWrappers;
using DAL.Interfaces;
using DTO.HRM;
using System.Data;

namespace DAL.HRM
{
    // ========================== PHÂN HỆ 5: NHẮN TIN NỘI BỘ ==========================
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
