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
        public async Task<ActionResult<In_ApiResponse<List<TodoTaskDto>>>> GetTasks(
            [FromQuery] string? assignedToId, [FromQuery] string? departmentId, [FromQuery] string? status, CancellationToken ct)
            => Ok(ResponseExtention<List<TodoTaskDto>>.Ok(await _service.GetTasksAsync(assignedToId, departmentId, status, ct)));

        [HttpGet("{taskId:guid}")]
        [HrmAuthorize("HRM.Task.Read")]
        public async Task<ActionResult<In_ApiResponse<TodoTaskDto>>> GetById(Guid taskId, CancellationToken ct)
            => Ok(ResponseExtention<TodoTaskDto>.Ok(await _service.GetTaskByIdAsync(taskId, ct)));

        [HttpPost]
        [HrmAuthorize("HRM.Task.Assign")]
        public async Task<ActionResult<In_ApiResponse<Guid>>> Create([FromBody] object requestObj, CancellationToken ct)
        {
            CreateTodoTaskRequestDto request = ApiRequestMapper.MapAndValidate<CreateTodoTaskRequestDto, CreateTodoTaskRequestDto>(requestObj);
            HrmJwtPrincipal principal = HttpContext.GetHrmPrincipal()!;
            Guid id = await _service.CreateTaskAsync(request, principal.EmployeeId ?? principal.Username, ct);
            return Ok(ResponseExtention<Guid>.Ok(id, "Giao nhiệm vụ thành công."));
        }

        [HttpPost("{taskId:guid}/stage")]
        [HrmAuthorize("HRM.Task.Test")]
        public async Task<ActionResult<In_ApiResponse<object>>> TransitionStage(Guid taskId, [FromBody] object requestObj, CancellationToken ct)
        {
            UpdateTaskStageRequestDto request = ApiRequestMapper.MapAndValidate<UpdateTaskStageRequestDto, UpdateTaskStageRequestDto>(requestObj);
            await _service.TransitionStageAsync(taskId, request, ct);
            return Ok(ResponseExtention<object>.Ok(null, $"Đã chuyển trạng thái nhiệm vụ sang '{request.TargetStatus}'."));
        }

        [HttpPost("{taskId:guid}/evaluate")]
        [HrmAuthorize("HRM.Task.Evaluate")]
        public async Task<ActionResult<In_ApiResponse<object>>> Evaluate(Guid taskId, [FromBody] object requestObj, CancellationToken ct)
        {
            EvaluateTaskRequestDto request = ApiRequestMapper.MapAndValidate<EvaluateTaskRequestDto, EvaluateTaskRequestDto>(requestObj);
            await _service.EvaluateTaskAsync(taskId, request, ct);
            decimal starRating = Math.Round(request.Score10 / 2.0m, 2);
            return Ok(ResponseExtention<object>.Ok(new { request.Score10, StarRating = starRating }, "Đã hoàn thành và đánh giá nhiệm vụ."));
        }

        [HttpPost("{taskId:guid}/comments")]
        [HrmAuthorize("HRM.Task.Read")]
        public async Task<ActionResult<In_ApiResponse<long>>> AddComment(Guid taskId, [FromBody] object requestObj, CancellationToken ct)
            {
            TodoTaskCommentDto request = ApiRequestMapper.MapAndValidate<TodoTaskCommentDto, TodoTaskCommentDto>(requestObj);
            return  Ok(ResponseExtention<long>.Ok(await _service.AddCommentAsync(taskId, request, ct), "Đã thêm bình luận."));
        }
    }
}
