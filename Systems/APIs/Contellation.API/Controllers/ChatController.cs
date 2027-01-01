// Thay đổi: Đồng bộ sang chuẩn interface In_/thực thể En_ sau khi tách các file DTO cũ.
using DTO.Interfaces.HRM;
using Contellation.API.Authentication.Attribute;
// Thêm mới: Controller nhắn tin nội bộ trong nền tảng (Direct, Group, Department, Task).
using BLL.Interfaces;
using Contellation.API.Extensions.Request;
using Contellation.API.Extensions.Response;
using Contellation.API.Middleware;
using DTO.HRM;
using DTO.Interfaces.Configs;
using Microsoft.AspNetCore.Mvc;

namespace Contellation.API.Controllers
{
    [ApiController]
    [ContellationModule("HRM")]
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
        // Sửa: Cho phép employeeId tùy chọn; nếu bỏ trống thì lấy theo EmployeeId của phiên đăng nhập (quản trị viên không có EmployeeId sẽ xem toàn bộ hội thoại trong phạm vi công ty).
        public async Task<ActionResult<In_ApiResponse<List<In_ChatConversation>>>> GetConversations([FromQuery] string? employeeId = null, CancellationToken ct = default)
        {
            string? resolved = !string.IsNullOrWhiteSpace(employeeId) ? employeeId : HttpContext.GetHrmPrincipal()?.EmployeeId;
            return Ok(ResponseExtention<List<In_ChatConversation>>.Ok(await _service.GetEmployeeConversationsAsync(resolved, ct)));
        }

        // Thêm mới: Endpoint trả danh sách hội thoại kèm số tin chưa đọc và tin nhắn mới nhất cho ứng dụng Mobile & Desktop.
        [HttpGet("conversations/summaries")]
        [HrmAuthorize("HRM.Chat.Send")]
        public async Task<ActionResult<In_ApiResponse<List<In_ChatConversationSummary>>>> GetConversationSummaries([FromQuery] string? employeeId = null, CancellationToken ct = default)
        {
            string? resolved = !string.IsNullOrWhiteSpace(employeeId) ? employeeId : HttpContext.GetHrmPrincipal()?.EmployeeId;
            return Ok(ResponseExtention<List<In_ChatConversationSummary>>.Ok(await _service.GetConversationSummariesAsync(resolved, ct)));
        }

        [HttpPost("conversations")]
        [HrmAuthorize("HRM.Chat.Send")]
        public async Task<ActionResult<In_ApiResponse<Guid>>> CreateConversation([FromBody] object requestObj, CancellationToken ct)
            {
            In_CreateConversationRequest request = ApiRequestMapper.MapAndValidate<In_CreateConversationRequest, En_CreateConversationRequest>(requestObj);
            return  Ok(ResponseExtention<Guid>.Ok(await _service.CreateConversationAsync(request, ct), "Tạo cuộc hội thoại thành công."));
        }

        [HttpGet("conversations/{conversationId:guid}/messages")]
        [HrmAuthorize("HRM.Chat.Send")]
        public async Task<ActionResult<In_ApiResponse<List<In_ChatMessage>>>> GetMessages(Guid conversationId, [FromQuery] int limit = 50, CancellationToken ct = default)
            => Ok(ResponseExtention<List<In_ChatMessage>>.Ok(await _service.GetMessagesAsync(conversationId, limit, ct)));

        [HttpPost("conversations/{conversationId:guid}/messages")]
        [HrmAuthorize("HRM.Chat.Send")]
        public async Task<ActionResult<In_ApiResponse<long>>> SendMessage(Guid conversationId, [FromBody] object requestObj, CancellationToken ct)
            {
            In_SendMessageRequest request = ApiRequestMapper.MapAndValidate<In_SendMessageRequest, En_SendMessageRequest>(requestObj);
            return  Ok(ResponseExtention<long>.Ok(await _service.SendMessageAsync(conversationId, request, ct), "Gửi tin nhắn thành công."));
        }

        [HttpPost("conversations/{conversationId:guid}/read")]
        [HrmAuthorize("HRM.Chat.Send")]
        public async Task<ActionResult<In_ApiResponse<object>>> MarkRead(Guid conversationId, [FromBody] object requestObj, CancellationToken ct)
        {
            In_MarkMessageReadRequest request = ApiRequestMapper.MapAndValidate<In_MarkMessageReadRequest, En_MarkMessageReadRequest>(requestObj);
            await _service.MarkMessageReadAsync(conversationId, request, ct);
            return Ok(ResponseExtention<object>.Ok(null, "Đã đánh dấu đã đọc."));
        }
    }
}
