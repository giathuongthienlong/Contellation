// Thêm mới: Thực thể công việc TodoTask đầy đủ kế thừa En_CreateTodoTaskRequest ánh xạ bảng [TodoTask] và [vw_TodoTaskDetail].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;

namespace DTO.HRM
{
    [SqlTable("TodoTask", Schema = "dbo", ViewName = "vw_TodoTaskDetail")]
    public sealed class En_TodoTask : En_CreateTodoTaskRequest, In_TodoTask
    {
        [SqlKey]
        public Guid TaskId { get; set; }

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        [SqlColumn("ParentTaskCode", ReadOnly = true, ViewOnly = true)]
        public string? ParentTaskCode { get; set; }

        public string Status { get; set; } = "Assigned"; // Sửa: Mặc định dùng trạng thái hợp lệ trong SQL Server.

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        [SqlColumn("StatusName", ReadOnly = true, ViewOnly = true)]
        public string StatusName { get; set; } = string.Empty;

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        [SqlColumn("AssignedByName", ReadOnly = true, ViewOnly = true)]
        public string? AssignedByName { get; set; }

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        [SqlColumn("AssignedToName", ReadOnly = true, ViewOnly = true)]
        public string? AssignedToName { get; set; }

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        [SqlColumn("AssignedDepartmentName", ReadOnly = true, ViewOnly = true)]
        public string? AssignedDepartmentName { get; set; }

        public string? TesterEmployeeId { get; set; }

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        [SqlColumn("TesterName", ReadOnly = true, ViewOnly = true)]
        public string? TesterName { get; set; }

        public DateTime? TestedAt { get; set; }
        public string? TestResult { get; set; }
        public decimal? Score10 { get; set; }
        // Sửa: StarRating là cột tính toán do SQL Server tự sinh nên không ghi giá trị vào cột này.
        [SqlColumn("StarRating", ReadOnly = true)]
        public decimal? StarRating { get; set; }
        public string? EvaluatedByEmployeeId { get; set; }

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        [SqlColumn("EvaluatedByName", ReadOnly = true, ViewOnly = true)]
        public string? EvaluatedByName { get; set; }

        public DateTime? EvaluatedAt { get; set; }
        public string? EvaluationComment { get; set; }
        public DateTime? CompletedAt { get; set; }

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        [SqlColumn("IsLate", ReadOnly = true, ViewOnly = true)]
        public bool IsLate { get; set; }

        public string? UpdateBy { get; set; }
        public DateTime? UpdateTime { get; set; }

        [SqlSoftDeleteColumn]
        public bool IsDeleted { get; set; }
    
        // Thêm mới: Cột CompanyId của bảng để bộ sinh truy vấn tự lọc theo phạm vi công ty của request và ép công ty khi thêm mới.
        [SqlTenantColumn]
        public string CompanyId { get; set; } = string.Empty;

    }
}
