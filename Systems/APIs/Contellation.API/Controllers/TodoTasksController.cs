// Thay đổi: Đồng bộ sang chuẩn interface In_/thực thể En_ sau khi tách các file DTO cũ.
using DTO.Interfaces.HRM;
using Contellation.API.Authentication.Attribute;
// Thêm mới: Controller quản lý To-do Task phân cấp theo phòng ban/cấp bậc, quy trình 3 bước và chấm điểm thang 10 (5 sao).
using BLL.Interfaces;
using Contellation.API.Extensions.Request;
using Contellation.API.Extensions.Response;
using Contellation.API.Middleware;
using DTO.HRM;
using DTO.Interfaces.Configs;
using DTO.Response;
using Microsoft.AspNetCore.Mvc;

namespace Contellation.API.Controllers
{
    [ApiController]
    [ContellationModule("HRM")]
    [Route("api/hrm/tasks")]
    public sealed class TodoTasksController : ControllerBase
    {
        private readonly In_TodoTaskService _service;

        public TodoTasksController(In_TodoTaskService service)
        {
            _service = service;
        }

        [HttpGet]
        [HrmAuthorize("HRM.Task.Read")]
        public async Task<ActionResult<In_ApiResponse<List<In_TodoTask>>>> GetTasks(
            [FromQuery] string? assignedToId, [FromQuery] string? departmentId, [FromQuery] string? status, CancellationToken ct)
            => Ok(ResponseExtention<List<In_TodoTask>>.Ok(await _service.GetTasksAsync(assignedToId, departmentId, status, ct)));

        [HttpGet("{taskId:guid}")]
        [HrmAuthorize("HRM.Task.Read")]
        public async Task<ActionResult<In_ApiResponse<In_TodoTask>>> GetById(Guid taskId, CancellationToken ct)
            => Ok(ResponseExtention<In_TodoTask>.Ok(await _service.GetTaskByIdAsync(taskId, ct)));

        [HttpPost]
        [HrmAuthorize("HRM.Task.Assign")]
        public async Task<ActionResult<In_ApiResponse<Guid>>> Create([FromBody] object requestObj, CancellationToken ct)
        {
            In_TodoTaskCore request = ApiRequestMapper.MapAndValidate<In_TodoTaskCore, En_CreateTodoTaskRequest>(requestObj);
            HrmJwtPrincipal principal = HttpContext.GetHrmPrincipal()!;
            Guid id = await _service.CreateTaskAsync(request, principal.EmployeeId ?? principal.Username, ct);
            return Ok(ResponseExtention<Guid>.Ok(id, "Giao nhiệm vụ thành công."));
        }

        [HttpPost("{taskId:guid}/stage")]
        [HrmAuthorize("HRM.Task.Test")]
        public async Task<ActionResult<In_ApiResponse<object>>> TransitionStage(Guid taskId, [FromBody] object requestObj, CancellationToken ct)
        {
            In_UpdateTaskStageRequest request = ApiRequestMapper.MapAndValidate<In_UpdateTaskStageRequest, En_UpdateTaskStageRequest>(requestObj);
            await _service.TransitionStageAsync(taskId, request, ct);
            return Ok(ResponseExtention<object>.Ok(null, $"Đã chuyển trạng thái nhiệm vụ sang '{request.TargetStatus}'."));
        }

        [HttpPost("{taskId:guid}/evaluate")]
        [HrmAuthorize("HRM.Task.Evaluate")]
        public async Task<ActionResult<In_ApiResponse<object>>> Evaluate(Guid taskId, [FromBody] object requestObj, CancellationToken ct)
        {
            In_EvaluateTaskRequest request = ApiRequestMapper.MapAndValidate<In_EvaluateTaskRequest, En_EvaluateTaskRequest>(requestObj);
            await _service.EvaluateTaskAsync(taskId, request, ct);
            decimal starRating = Math.Round(request.Score10 / 2.0m, 2);
            return Ok(ResponseExtention<object>.Ok(new { request.Score10, StarRating = starRating }, "Đã hoàn thành và đánh giá nhiệm vụ."));
        }

        [HttpPost("{taskId:guid}/comments")]
        [HrmAuthorize("HRM.Task.Read")]
        public async Task<ActionResult<In_ApiResponse<long>>> AddComment(Guid taskId, [FromBody] object requestObj, CancellationToken ct)
            {
            In_TodoTaskComment request = ApiRequestMapper.MapAndValidate<In_TodoTaskComment, En_TodoTaskComment>(requestObj);
            return  Ok(ResponseExtention<long>.Ok(await _service.AddCommentAsync(taskId, request, ct), "Đã thêm bình luận."));
        }

        // Thêm mới: Endpoint đọc danh sách bình luận của nhiệm vụ cho màn hình 04.1 To-do Kanban.
        [HttpGet("{taskId:guid}/comments")]
        [HrmAuthorize("HRM.Task.View")]
        public async Task<ActionResult<In_ApiResponse<List<In_TodoTaskComment>>>> GetComments(Guid taskId, CancellationToken ct)
            => Ok(ResponseExtention<List<In_TodoTaskComment>>.Ok(await _service.GetCommentsAsync(taskId, ct)));

        // Thêm mới: Endpoint đọc lịch sử chuyển bước của nhiệm vụ cho màn hình 04.1 To-do Kanban.
        [HttpGet("{taskId:guid}/history")]
        [HrmAuthorize("HRM.Task.View")]
        public async Task<ActionResult<In_ApiResponse<List<In_TodoTaskHistory>>>> GetHistory(Guid taskId, CancellationToken ct)
            => Ok(ResponseExtention<List<In_TodoTaskHistory>>.Ok(await _service.GetHistoryAsync(taskId, ct)));
    }
}
