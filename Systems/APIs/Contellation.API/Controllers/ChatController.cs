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
        public async Task<ActionResult<In_ApiResponse<List<ChatConversationDto>>>> GetConversations([FromQuery] string employeeId, CancellationToken ct)
            => Ok(ResponseExtention<List<ChatConversationDto>>.Ok(await _service.GetEmployeeConversationsAsync(employeeId, ct)));

        [HttpPost("conversations")]
        [HrmAuthorize("HRM.Chat.Send")]
        public async Task<ActionResult<In_ApiResponse<Guid>>> CreateConversation([FromBody] object requestObj, CancellationToken ct)
            {
            CreateConversationRequestDto request = ApiRequestMapper.MapAndValidate<CreateConversationRequestDto, CreateConversationRequestDto>(requestObj);
            return  Ok(ResponseExtention<Guid>.Ok(await _service.CreateConversationAsync(request, ct), "Tạo cuộc hội thoại thành công."));
        }

        [HttpGet("conversations/{conversationId:guid}/messages")]
        [HrmAuthorize("HRM.Chat.Send")]
        public async Task<ActionResult<In_ApiResponse<List<ChatMessageDto>>>> GetMessages(Guid conversationId, [FromQuery] int limit = 50, CancellationToken ct = default)
            => Ok(ResponseExtention<List<ChatMessageDto>>.Ok(await _service.GetMessagesAsync(conversationId, limit, ct)));

        [HttpPost("conversations/{conversationId:guid}/messages")]
        [HrmAuthorize("HRM.Chat.Send")]
        public async Task<ActionResult<In_ApiResponse<long>>> SendMessage(Guid conversationId, [FromBody] object requestObj, CancellationToken ct)
            {
            SendMessageRequestDto request = ApiRequestMapper.MapAndValidate<SendMessageRequestDto, SendMessageRequestDto>(requestObj);
            return  Ok(ResponseExtention<long>.Ok(await _service.SendMessageAsync(conversationId, request, ct), "Gửi tin nhắn thành công."));
        }

        [HttpPost("conversations/{conversationId:guid}/read")]
        [HrmAuthorize("HRM.Chat.Send")]
        public async Task<ActionResult<In_ApiResponse<object>>> MarkRead(Guid conversationId, [FromBody] object requestObj, CancellationToken ct)
        {
            MarkMessageReadRequestDto request = ApiRequestMapper.MapAndValidate<MarkMessageReadRequestDto, MarkMessageReadRequestDto>(requestObj);
            await _service.MarkMessageReadAsync(conversationId, request, ct);
            return Ok(ResponseExtention<object>.Ok(null, "Đã đánh dấu đã đọc."));
        }
    }
}
