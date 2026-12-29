// Thêm mới: Thực thể tạo công việc TodoTask (lớp nền cho En_TodoTask, không trùng lặp thuộc tính).
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("TodoTask", Schema = "dbo")]
    public class En_CreateTodoTaskRequest : In_TodoTaskCore
    {
        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(30)]
        [Display(Name = "Mã công việc")]
        public string TaskCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(200)]
        [Display(Name = "Tiêu đề công việc")]
        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }
        public Guid? ParentTaskId { get; set; }

        [Required]
        [StringLength(12)]
        public string AssignedByEmployeeId { get; set; } = string.Empty;

        [StringLength(12)]
        public string? AssignedToEmployeeId { get; set; }

        [StringLength(10)]
        public string? AssignedDepartmentId { get; set; }

        [Range(1, 5)]
        public byte HierarchyLevel { get; set; } = 1;

        [Range(1, 4)]
        public byte Priority { get; set; } = 2;

        [Range(0.1, 100)]
        public decimal Weight { get; set; } = 1.00m;

        public DateTime? StartDate { get; set; }
        public DateTime? DueDate { get; set; }
    }
}
