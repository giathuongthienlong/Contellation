// Thêm mới: Thực thể phân ca nhân sự ánh xạ bảng [EmployeeShiftSchedule].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("EmployeeShiftSchedule", Schema = "dbo")]
    public sealed class En_EmployeeShiftSchedule : In_EmployeeShiftSchedule
    {
        [SqlKey]
        [SqlIdentity]
        public long ScheduleId { get; set; }

        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(12)]
        [Display(Name = "Mã nhân viên")]
        public string IdEmployee { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(15)]
        [Display(Name = "Mã ca làm việc")]
        public string ShiftId { get; set; } = string.Empty;

        public DateTime WorkDate { get; set; }
        public bool IsDayOff { get; set; }
        public string? Note { get; set; }
        public string? UpdateBy { get; set; }
        [SqlSoftDeleteColumn]
        public bool IsDeleted { get; set; }
    
        // Thêm mới: Cột CompanyId của bảng để bộ sinh truy vấn tự lọc theo phạm vi công ty của request và ép công ty khi thêm mới.
        [SqlTenantColumn]
        [StringLength(50)]
        public string CompanyId { get; set; } = string.Empty;

    }
}
