// Thêm mới: Các DTO cho phân hệ 2 (Ca làm việc gồm Part-time/Ca gãy, phân ca, chấm công, nghỉ phép và tăng ca).
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    public sealed class ShiftTypeDto
    {
        public string ShiftTypeId { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string? Description { get; set; }
    }

    public sealed class WorkShiftSegmentDto
    {
        public int SegmentId { get; set; }
        public string ShiftId { get; set; } = string.Empty;
        public byte SegmentOrder { get; set; }
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public bool IsOvernight { get; set; }
    }

    /// <summary>Thông tin ca làm việc đọc từ [vw_WorkShiftDetail] (bao gồm khung giờ Part-time/Ca gãy).</summary>
    public sealed class WorkShiftDto
    {
        public string ShiftId { get; set; } = string.Empty;
        public string ShiftCode { get; set; } = string.Empty;
        public string ShiftName { get; set; } = string.Empty;
        public string ShiftTypeId { get; set; } = string.Empty;
        public string ShiftTypeName { get; set; } = string.Empty;
        public TimeSpan StartTime { get; set; }
        public TimeSpan EndTime { get; set; }
        public decimal StandardHours { get; set; }
        public decimal WorkDayCredit { get; set; }
        public int GraceLateMinutes { get; set; }
        public int GraceEarlyMinutes { get; set; }
        public bool IsOvernight { get; set; }
        public decimal NightShiftBonusRate { get; set; }
        public int SegmentCount { get; set; }
        public string? SegmentTimes { get; set; }
        public List<WorkShiftSegmentDto> Segments { get; set; } = new();
    }

    public sealed class EmployeeShiftScheduleDto
    {
        public long ScheduleId { get; set; }

        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(12)]
        [Display(Name = "Mã nhân viên")]
        public string IdEmployee { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(10)]
        [Display(Name = "Mã ca làm việc")]
        public string ShiftId { get; set; } = string.Empty;

        [Required]
        public DateTime WorkDate { get; set; }

        public bool IsDayOff { get; set; }
        [StringLength(250)] public string? Note { get; set; }
    }

    /// <summary>Yêu cầu chấm công vào/ra theo ca.</summary>
    public sealed class AttendanceCheckRequestDto
    {
        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(12)]
        [Display(Name = "Mã nhân viên")]
        public string IdEmployee { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(10)]
        [Display(Name = "Mã ca làm việc")]
        public string ShiftId { get; set; } = string.Empty;

        public DateTime? WorkDate { get; set; }

        [RegularExpression("^(Biometric|FaceID|QR|App|Manual)$", ErrorMessage = "{0} không hợp lệ.")]
        [Display(Name = "Phương thức chấm công")]
        public string CheckInMethod { get; set; } = "App";

        [StringLength(300)]
        public string? Note { get; set; }
    }

    /// <summary>Chi tiết chấm công đọc từ [vw_AttendanceDetail].</summary>
    public sealed class AttendanceDetailDto
    {
        public long AttendanceId { get; set; }
        public DateTime WorkDate { get; set; }
        public string IdEmployee { get; set; } = string.Empty;
        public string EmployeeName { get; set; } = string.Empty;
        public string? DepartmentName { get; set; }
        public string ShiftId { get; set; } = string.Empty;
        public string ShiftCode { get; set; } = string.Empty;
        public string ShiftName { get; set; } = string.Empty;
        public string ShiftTypeName { get; set; } = string.Empty;
        public string? ShiftSegmentTimes { get; set; }
        public DateTime? CheckInTime { get; set; }
        public DateTime? CheckOutTime { get; set; }
        public string CheckInMethod { get; set; } = string.Empty;
        public int LateMinutes { get; set; }
        public int EarlyLeaveMinutes { get; set; }
        public decimal WorkedHours { get; set; }
        public decimal OvertimeHours { get; set; }
        public string? OvertimeType { get; set; }
        public decimal WorkDayEarned { get; set; }
        public string AttendanceStatus { get; set; } = string.Empty;
        public string? Note { get; set; }
    }

    public sealed class LeaveRequestDto
    {
        public long LeaveRequestId { get; set; }

        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(12)]
        [Display(Name = "Mã nhân viên")]
        public string IdEmployee { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(10)]
        [Display(Name = "Loại nghỉ phép")]
        public string LeaveTypeId { get; set; } = "LV_AL";

        [Required] public DateTime FromDate { get; set; }
        [Required] public DateTime ToDate { get; set; }

        [Range(0.5, 180, ErrorMessage = "{0} phải từ {1} đến {2} ngày.")]
        [Display(Name = "Số ngày nghỉ")]
        public decimal TotalDays { get; set; }

        [StringLength(500)] public string? Reason { get; set; }
        public string Status { get; set; } = "Pending";
    }

    public sealed class OvertimeRequestDto
    {
        public long OvertimeRequestId { get; set; }

        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(12)]
        [Display(Name = "Mã nhân viên")]
        public string IdEmployee { get; set; } = string.Empty;

        [Required] public DateTime WorkDate { get; set; }
        [Required] public TimeSpan FromTime { get; set; }
        [Required] public TimeSpan ToTime { get; set; }

        [Range(0.5, 12, ErrorMessage = "{0} phải từ {1} đến {2} giờ.")]
        [Display(Name = "Số giờ tăng ca")]
        public decimal OvertimeHours { get; set; }

        [Required]
        [RegularExpression("^(Weekday|Weekend|Holiday)$", ErrorMessage = "{0} phải là Weekday, Weekend hoặc Holiday.")]
        [Display(Name = "Loại tăng ca")]
        public string OvertimeType { get; set; } = "Weekday";

        public bool IsNightOvertime { get; set; }
        [StringLength(500)] public string? Reason { get; set; }
        public string Status { get; set; } = "Pending";
    }
}
