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

        [SqlColumn("ParentTaskCode", ReadOnly = true)]
        public string? ParentTaskCode { get; set; }

        public string Status { get; set; } = "Backlog";

        [SqlColumn("StatusName", ReadOnly = true)]
        public string StatusName { get; set; } = string.Empty;

        [SqlColumn("AssignedByName", ReadOnly = true)]
        public string? AssignedByName { get; set; }

        [SqlColumn("AssignedToName", ReadOnly = true)]
        public string? AssignedToName { get; set; }

        [SqlColumn("AssignedDepartmentName", ReadOnly = true)]
        public string? AssignedDepartmentName { get; set; }

        public string? TesterEmployeeId { get; set; }

        [SqlColumn("TesterName", ReadOnly = true)]
        public string? TesterName { get; set; }

        public DateTime? TestedAt { get; set; }
        public string? TestResult { get; set; }
        public decimal? Score10 { get; set; }
        public decimal? StarRating { get; set; }
        public string? EvaluatedByEmployeeId { get; set; }

        [SqlColumn("EvaluatedByName", ReadOnly = true)]
        public string? EvaluatedByName { get; set; }

        public DateTime? EvaluatedAt { get; set; }
        public string? EvaluationComment { get; set; }
        public DateTime? CompletedAt { get; set; }

        [SqlColumn("IsLate", ReadOnly = true)]
        public bool IsLate { get; set; }

        public string? UpdateBy { get; set; }
        public DateTime? UpdateTime { get; set; }

        [SqlSoftDeleteColumn]
        public bool IsDeleted { get; set; }
    }
}
