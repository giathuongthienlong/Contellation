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

        // Thêm mới: Tính tóm tắt hội thoại (tin nhắn cuối + số tin chưa đọc) hoàn toàn bằng In_SqlExecute (không viết tay SQL).
        public async Task<List<In_ChatConversationSummary>> GetConversationSummariesAsync(string? employeeId, CancellationToken ct = default)
        {
            List<In_ChatConversation> convs = await GetEmployeeConversationsAsync(employeeId, ct).ConfigureAwait(false);
            if (convs.Count == 0)
            {
                return new List<In_ChatConversationSummary>();
            }

            HashSet<long> readMessageIds = new();
            if (!string.IsNullOrWhiteSpace(employeeId))
            {
                var readFilter = new SqlQueryFilter();
                readFilter.Equals[nameof(En_MarkMessageReadRequest.IdEmployee)] = employeeId.Trim();
                List<En_MarkMessageReadRequest> reads = await _db.HrmDb.SelectAsync<En_MarkMessageReadRequest>(readFilter, ct).ConfigureAwait(false);
                foreach (En_MarkMessageReadRequest r in reads)
                {
                    readMessageIds.Add(r.MessageId);
                }
            }

            List<In_ChatConversationSummary> result = new(convs.Count);
            foreach (In_ChatConversation conv in convs)
            {
                List<In_ChatMessage> msgs = await GetMessagesAsync(conv.ConversationId, 50, ct).ConfigureAwait(false);
                // Sửa: Chọn tin nhắn mới nhất theo SentAt giảm dần và MessageId giảm dần để tránh nhầm thứ tự khi hai tin gửi trong cùng một giây.
                In_ChatMessage? last = msgs.OrderByDescending(m => m.SentAt).ThenByDescending(m => m.MessageId).FirstOrDefault();

                int unread = 0;
                if (!string.IsNullOrWhiteSpace(employeeId))
                {
                    string emp = employeeId.Trim();
                    foreach (In_ChatMessage m in msgs)
                    {
                        if (!string.Equals(m.SenderEmployeeId, emp, StringComparison.OrdinalIgnoreCase) && !readMessageIds.Contains(m.MessageId))
                        {
                            unread++;
                        }
                    }
                }

                result.Add(new En_ChatConversationSummary
                {
                    ConversationId = conv.ConversationId,
                    ConversationType = conv.ConversationType,
                    Title = conv.Title,
                    IdDepartment = conv.IdDepartment,
                    TaskId = conv.TaskId,
                    CreatedBy = conv.CreatedBy,
                    CreateTime = conv.CreateTime,
                    IsArchived = conv.IsArchived,
                    CompanyId = conv.CompanyId,
                    UnreadCount = unread,
                    LastMessageId = last?.MessageId,
                    LastMessageContent = last?.Content,
                    LastMessageSenderName = last?.SenderName,
                    LastMessageAt = last?.SentAt ?? conv.CreateTime
                });
            }

            return result.OrderByDescending(x => x.LastMessageAt ?? x.CreateTime).ToList();
        }

        // Sửa: Kiểm tra tồn tại trước khi chèn [ChatMessageRead] để gọi đánh dấu đã đọc nhiều lần không bị lỗi trùng khóa.
        public async Task MarkMessageReadAsync(Guid conversationId, In_MarkMessageReadRequest request, CancellationToken ct = default)
        {
            var check = new SqlQueryFilter();
            check.Equals[nameof(En_MarkMessageReadRequest.MessageId)] = request.MessageId;
            check.Equals[nameof(En_MarkMessageReadRequest.IdEmployee)] = request.IdEmployee;
            List<En_MarkMessageReadRequest> existing = await _db.HrmDb.SelectAsync<En_MarkMessageReadRequest>(check, ct).ConfigureAwait(false);
            if (existing.Count > 0)
            {
                return;
            }

            var entity = new En_MarkMessageReadRequest
            {
                MessageId = request.MessageId,
                IdEmployee = request.IdEmployee
            };
            await _db.HrmDb.InsertAsync(entity, ct).ConfigureAwait(false);
        }
    }
}
