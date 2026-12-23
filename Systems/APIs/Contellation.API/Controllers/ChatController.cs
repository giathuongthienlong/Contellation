// Thêm mới: Controller nhắn tin nội bộ trong nền tảng (Direct, Group, Department, Task).
using BLL.HRM;
using Contellation.API.Middleware;
using DTO.HRM;
using Microsoft.AspNetCore.Mvc;

namespace Contellation.API.Controllers
{
    [ApiController]
    [Route("api/hrm/chat")]
    public sealed class ChatController : ControllerBase
    {
        private readonly In_ChatService _service;

        public ChatController(In_ChatService service)
        {
            _service = service;
        }

        [HttpGet("conversations")]
        [HrmAuthorize("HRM.Chat.Send")]
        public async Task<ActionResult<ApiResponse<List<ChatConversationDto>>>> GetConversations([FromQuery] string employeeId, CancellationToken ct)
            => Ok(ApiResponse<List<ChatConversationDto>>.Ok(await _service.GetEmployeeConversationsAsync(employeeId, ct)));

        [HttpPost("conversations")]
        [HrmAuthorize("HRM.Chat.Send")]
        public async Task<ActionResult<ApiResponse<Guid>>> CreateConversation([FromBody] CreateConversationRequestDto request, CancellationToken ct)
            => Ok(ApiResponse<Guid>.Ok(await _service.CreateConversationAsync(request, ct), "Tạo cuộc hội thoại thành công."));

        [HttpGet("conversations/{conversationId:guid}/messages")]
        [HrmAuthorize("HRM.Chat.Send")]
        public async Task<ActionResult<ApiResponse<List<ChatMessageDto>>>> GetMessages(Guid conversationId, [FromQuery] int limit = 50, CancellationToken ct = default)
            => Ok(ApiResponse<List<ChatMessageDto>>.Ok(await _service.GetMessagesAsync(conversationId, limit, ct)));

        [HttpPost("conversations/{conversationId:guid}/messages")]
        [HrmAuthorize("HRM.Chat.Send")]
        public async Task<ActionResult<ApiResponse<long>>> SendMessage(Guid conversationId, [FromBody] SendMessageRequestDto request, CancellationToken ct)
            => Ok(ApiResponse<long>.Ok(await _service.SendMessageAsync(conversationId, request, ct), "Gửi tin nhắn thành công."));

        [HttpPost("conversations/{conversationId:guid}/read")]
        [HrmAuthorize("HRM.Chat.Send")]
        public async Task<ActionResult<ApiResponse<object>>> MarkRead(Guid conversationId, [FromBody] MarkMessageReadRequestDto request, CancellationToken ct)
        {
            await _service.MarkMessageReadAsync(conversationId, request, ct);
            return Ok(ApiResponse<object>.Ok(null, "Đã đánh dấu đã đọc."));
        }
    }
}
