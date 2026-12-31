// Thay đổi: Chuyển toàn bộ ChatRepository sang sử dụng bộ sinh truy vấn tự động In_SqlExecute (không viết tay SQL).
using Contellation.General.Interfaces.Server;
using DAL.Interfaces;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class ChatRepository : In_ChatRepository
    {
        private readonly In_HrmDbContext _db;

        public ChatRepository(In_HrmDbContext db)
        {
            _db = db;
        }

        // Sửa: Cho phép employeeId rỗng (ví dụ tài khoản quản trị không gắn mã nhân viên) để xem toàn bộ hội thoại trong phạm vi công ty được đọc.
        public async Task<List<In_ChatConversation>> GetEmployeeConversationsAsync(string? employeeId, CancellationToken ct = default)
        {
            List<In_ChatConversation> all = await _db.HrmDb.SelectAsync<In_ChatConversation, En_ChatConversation>(
                new SqlQueryFilter { OrderBy = nameof(En_ChatConversation.CreateTime), OrderDescending = true }, ct).ConfigureAwait(false);
            if (string.IsNullOrWhiteSpace(employeeId))
                return all;

            var pFilter = new SqlQueryFilter();
            pFilter.Equals[nameof(En_ChatParticipant.IdEmployee)] = employeeId.Trim();
            List<En_ChatParticipant> memberships = await _db.HrmDb.SelectAsync<En_ChatParticipant>(pFilter, ct).ConfigureAwait(false);
            if (memberships.Count == 0) return new List<In_ChatConversation>();

            var ids = memberships.Select(m => m.ConversationId).Distinct().ToHashSet();
            return all.Where(c => ids.Contains(c.ConversationId)).ToList();
        }

        public async Task<Guid> CreateConversationAsync(In_CreateConversationRequest request, CancellationToken ct = default)
        {
            Guid convId = Guid.NewGuid();
            var conv = new En_ChatConversation
            {
                ConversationId = convId,
                ConversationType = request.ConversationType,
                Title = request.Title,
                IdDepartment = request.IdDepartment,
                TaskId = request.TaskId,
                CreatedBy = request.CreatedBy,
                CreateTime = DateTime.Now,
                IsArchived = false
            };
            await _db.HrmDb.InsertAsync(conv, ct).ConfigureAwait(false);

            var members = new HashSet<string>(StringComparer.OrdinalIgnoreCase) { request.CreatedBy };
            if (request.ParticipantEmployeeIds is not null)
            {
                foreach (string id in request.ParticipantEmployeeIds)
                    if (!string.IsNullOrWhiteSpace(id)) members.Add(id.Trim());
            }

            foreach (string empId in members)
            {
                await _db.HrmDb.InsertAsync(new En_ChatParticipant
                {
                    ConversationId = convId,
                    IdEmployee = empId,
                    MemberRole = string.Equals(empId, request.CreatedBy, StringComparison.OrdinalIgnoreCase) ? "Owner" : "Member"
                }, ct).ConfigureAwait(false);
            }
            return convId;
        }

        // Thêm mới: Đọc CompanyId của hội thoại (đã lọc theo phạm vi đọc của request) để kiểm tra quyền xem/gửi tin nhắn.
        public async Task<string?> GetConversationCompanyIdAsync(Guid conversationId, CancellationToken ct = default)
        {
            En_ChatConversation? conv = await _db.HrmDb.SelectByIdAsync<En_ChatConversation>(conversationId, ct: ct).ConfigureAwait(false);
            return conv?.CompanyId;
        }

        public Task<List<In_ChatMessage>> GetMessagesAsync(Guid conversationId, int limit = 50, CancellationToken ct = default)
        {
            var filter = new SqlQueryFilter
            {
                UseView = true,
                OrderBy = nameof(En_ChatMessage.SentAt),
                OrderDescending = true,
                PageIndex = 1,
                PageSize = Math.Clamp(limit, 1, 200)
            };
            filter.Equals[nameof(En_ChatMessage.ConversationId)] = conversationId;
            return _db.HrmDb.SelectAsync<In_ChatMessage, En_ChatMessage>(filter, ct);
        }

        public Task<long> SendMessageAsync(Guid conversationId, In_SendMessageRequest request, CancellationToken ct = default)
        {
            var msg = new En_ChatMessage
            {
                ConversationId = conversationId,
                SenderEmployeeId = request.SenderEmployeeId,
                MessageType = request.MessageType,
                Content = request.Content,
                ReplyToMessageId = request.ReplyToMessageId,
                SentAt = DateTime.Now
            };
            return _db.HrmDb.InsertAndGetIdentityAsync<En_ChatMessage, long>(msg, ct);
        }

        public Task MarkMessageReadAsync(Guid conversationId, In_MarkMessageReadRequest request, CancellationToken ct = default)
        {
            var entity = new En_MarkMessageReadRequest
            {
                MessageId = request.MessageId,
                IdEmployee = request.IdEmployee
            };
            return _db.HrmDb.InsertAsync(entity, ct);
        }
    }
}
