// Thêm mới: Các DTO cho phân hệ 3 (To-do Task 3 bước + thang 10/5 sao), phân hệ 4 (KPI & Lương chuẩn VN) và phân hệ 5 (Nhắn tin nội bộ).
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    // ========================== PHÂN HỆ 3: TO-DO TASK ==========================

    /// <summary>Thông tin To-do Task chi tiết đọc từ [vw_TodoTaskDetail].</summary>
    public sealed class TodoTaskDto
    {
        public Guid TaskId { get; set; }
        public string TaskCode { get; set; } = string.Empty;
        public string Title { get; set; } = string.Empty;
        public Guid? ParentTaskId { get; set; }
        public string? ParentTaskCode { get; set; }
        public byte HierarchyLevel { get; set; }
        public byte Priority { get; set; }
        public decimal Weight { get; set; }
        public string Status { get; set; } = "Assigned";
        public string StatusName { get; set; } = string.Empty;
        public string AssignedByEmployeeId { get; set; } = string.Empty;
        public string? AssignedByName { get; set; }
        public string? AssignedToEmployeeId { get; set; }
        public string? AssignedToName { get; set; }
        public string? AssignedDepartmentId { get; set; }
        public string? AssignedDepartmentName { get; set; }
        public string? TesterEmployeeId { get; set; }
        public string? TesterName { get; set; }
        public DateTime? TestedAt { get; set; }
        public string? TestResult { get; set; }
        public decimal? Score10 { get; set; }
        public decimal? StarRating { get; set; }
        public string? EvaluatedByEmployeeId { get; set; }
        public string? EvaluatedByName { get; set; }
        public DateTime? EvaluatedAt { get; set; }
        public string? EvaluationComment { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? DueDate { get; set; }
        public DateTime? CompletedAt { get; set; }
        public bool IsLate { get; set; }
    }

    /// <summary>Yêu cầu giao mới To-do Task theo cấp bậc / phòng ban.</summary>
    public sealed class CreateTodoTaskRequestDto
    {
        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(20, MinimumLength = 2)]
        [Display(Name = "Mã nhiệm vụ")]
        public string TaskCode { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(250, MinimumLength = 3)]
        [Display(Name = "Tiêu đề nhiệm vụ")]
        public string Title { get; set; } = string.Empty;

        public string? Description { get; set; }
        public Guid? ParentTaskId { get; set; }

        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(12)]
        [Display(Name = "Người giao việc")]
        public string AssignedByEmployeeId { get; set; } = string.Empty;

        [StringLength(12)]
        public string? AssignedToEmployeeId { get; set; }

        [StringLength(10)]
        public string? AssignedDepartmentId { get; set; }

        [Range(1, 10)]
        public byte HierarchyLevel { get; set; } = 1;

        [Range(1, 4, ErrorMessage = "{0} phải từ 1 (Thấp) đến 4 (Khẩn cấp).")]
        [Display(Name = "Độ ưu tiên")]
        public byte Priority { get; set; } = 2;

        [Range(0.1, 100, ErrorMessage = "{0} phải lớn hơn 0.")]
        [Display(Name = "Trọng số KPI")]
        public decimal Weight { get; set; } = 1.00m;

        public DateTime? StartDate { get; set; }
        public DateTime? DueDate { get; set; }
    }

    /// <summary>Yêu cầu chuyển bước quy trình 3 giai đoạn (Assigned -> Testing -> Completed, hoặc Testing trả về Assigned).</summary>
    public sealed class UpdateTaskStageRequestDto
    {
        [Required(ErrorMessage = "{0} không được để trống.")]
        [RegularExpression("^(Assigned|Testing|Completed)$", ErrorMessage = "{0} phải là Assigned, Testing hoặc Completed.")]
        [Display(Name = "Trạng thái đích")]
        public string TargetStatus { get; set; } = "Testing";

        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(12)]
        [Display(Name = "Người thực hiện chuyển bước")]
        public string ChangedByEmployeeId { get; set; } = string.Empty;

        [StringLength(12)]
        public string? TesterEmployeeId { get; set; }

        [RegularExpression("^(Passed|Returned)$", ErrorMessage = "{0} phải là Passed hoặc Returned.")]
        [Display(Name = "Kết quả kiểm thử")]
        public string? TestResult { get; set; }

        [StringLength(1000)]
        public string? Note { get; set; }
    }

    /// <summary>Yêu cầu đánh giá hoàn thành To-do Task theo thang điểm 10 (tự quy đổi sang 5 sao).</summary>
    public sealed class EvaluateTaskRequestDto
    {
        [Required(ErrorMessage = "{0} không được để trống.")]
        [Range(0.0, 10.0, ErrorMessage = "{0} phải nằm trong khoảng từ {1} đến {2}.")]
        [Display(Name = "Điểm đánh giá (thang 10)")]
        public decimal Score10 { get; set; }

        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(12)]
        [Display(Name = "Người đánh giá")]
        public string EvaluatedByEmployeeId { get; set; } = string.Empty;

        [StringLength(1000)]
        public string? EvaluationComment { get; set; }
    }

    public sealed class TodoTaskCommentDto
    {
        public long CommentId { get; set; }
        public Guid TaskId { get; set; }

        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(12)]
        [Display(Name = "Mã nhân viên")]
        public string IdEmployee { get; set; } = string.Empty;

        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(2000, MinimumLength = 1)]
        [Display(Name = "Nội dung bình luận")]
        public string Content { get; set; } = string.Empty;

        public DateTime CreateTime { get; set; }
    }

    // ========================== PHÂN HỆ 4: LƯƠNG VN & KPI ==========================

    public sealed class PayrollPeriodDto
    {
        [Required] [StringLength(10)] public string PeriodId { get; set; } = string.Empty;
        [Range(2020, 2100)] public short YearNum { get; set; }
        [Range(1, 12)] public byte MonthNum { get; set; }
        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }
        [Range(1, 31)] public decimal StandardWorkDays { get; set; } = 26m;
        public string Status { get; set; } = "Draft";
    }

    public sealed class CalculateKpiRequestDto
    {
        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(10)]
        [Display(Name = "Mã kỳ lương")]
        public string PeriodId { get; set; } = string.Empty;

        [StringLength(12)]
        public string? IdEmployee { get; set; }
    }

    public sealed class CalculatePayrollRequestDto
    {
        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(10)]
        [Display(Name = "Mã kỳ lương")]
        public string PeriodId { get; set; } = string.Empty;

        [StringLength(12)]
        public string? IdEmployee { get; set; }
    }

    /// <summary>Tổng hợp KPI đọc từ [vw_EmployeeKpiDetail].</summary>
    public sealed class EmployeeKpiDetailDto
    {
        public long KpiSummaryId { get; set; }
        public string PeriodId { get; set; } = string.Empty;
        public short YearNum { get; set; }
        public byte MonthNum { get; set; }
        public string IdEmployee { get; set; } = string.Empty;
        public string EmployeeName { get; set; } = string.Empty;
        public string? DepartmentName { get; set; }
        public int TotalTasks { get; set; }
        public int CompletedTasks { get; set; }
        public int OnTimeTasks { get; set; }
        public decimal TotalWeight { get; set; }
        public decimal KpiScore10 { get; set; }
        public decimal KpiStar5 { get; set; }
        public string? KpiGrade { get; set; }
        public decimal KpiBonusRate { get; set; }
        public decimal KpiBonusAmount { get; set; }
        public DateTime CalculatedAt { get; set; }
    }

    /// <summary>Phiếu lương chuẩn Việt Nam đọc từ [vw_PayrollSummary].</summary>
    public sealed class PayrollSummaryDto
    {
        public string PayId { get; set; } = string.Empty;
        public string? PeriodId { get; set; }
        public string IdEmployee { get; set; } = string.Empty;
        public string EmployeeName { get; set; } = string.Empty;
        public string? DepartmentName { get; set; }
        public string? PositionName { get; set; }
        public decimal BaseSalary { get; set; }
        public decimal InsuranceSalary { get; set; }
        public decimal TotalWorkDay { get; set; }
        public decimal ActualBasePay { get; set; }
        public decimal OvertimePay { get; set; }
        public decimal Allowance { get; set; }
        public decimal NonTaxableAllowance { get; set; }
        public decimal Bonus { get; set; }
        public decimal KpiBonus { get; set; }
        public decimal? KpiScore10 { get; set; }
        public decimal? KpiStar5 { get; set; }
        public string? KpiGrade { get; set; }
        public decimal GrossSalary { get; set; }
        public decimal SocialInsurance { get; set; }
        public decimal HealthInsurance { get; set; }
        public decimal UnemploymentInsurance { get; set; }
        public decimal PersonalDeduction { get; set; }
        public decimal DependentDeduction { get; set; }
        public decimal TaxableIncome { get; set; }
        public decimal PIT { get; set; }
        public decimal NetSalary { get; set; }
        public string PayrollStatus { get; set; } = "Draft";
    }

    // ========================== PHÂN HỆ 5: NHẮN TIN NỘI BỘ ==========================

    public sealed class ChatConversationDto
    {
        public Guid ConversationId { get; set; }
        public string ConversationType { get; set; } = "Direct";
        public string? Title { get; set; }
        public string? IdDepartment { get; set; }
        public Guid? TaskId { get; set; }
        public string CreatedBy { get; set; } = string.Empty;
        public DateTime CreateTime { get; set; }
        public bool IsArchived { get; set; }
    }

    public sealed class CreateConversationRequestDto
    {
        [Required(ErrorMessage = "{0} không được để trống.")]
        [RegularExpression("^(Direct|Group|Department|Task)$", ErrorMessage = "{0} phải là Direct, Group, Department hoặc Task.")]
        [Display(Name = "Loại hội thoại")]
        public string ConversationType { get; set; } = "Direct";

        [StringLength(200)]
        public string? Title { get; set; }

        [StringLength(10)]
        public string? IdDepartment { get; set; }

        public Guid? TaskId { get; set; }

        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(12)]
        [Display(Name = "Người tạo hội thoại")]
        public string CreatedBy { get; set; } = string.Empty;

        public List<string> ParticipantEmployeeIds { get; set; } = new();
    }

    public sealed class ChatMessageDto
    {
        public long MessageId { get; set; }
        public Guid ConversationId { get; set; }
        public string ConversationType { get; set; } = string.Empty;
        public string? ConversationTitle { get; set; }
        public string SenderEmployeeId { get; set; } = string.Empty;
        public string SenderName { get; set; } = string.Empty;
        public string MessageType { get; set; } = "Text";
        public string? Content { get; set; }
        public long? ReplyToMessageId { get; set; }
        public bool IsEdited { get; set; }
        public bool IsRecalled { get; set; }
        public DateTime SentAt { get; set; }
        public int AttachmentCount { get; set; }
        public string? AttachmentNames { get; set; }
        public DateTime? LastMessageAt { get; set; }
    }

    public sealed class SendMessageRequestDto
    {
        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(12)]
        [Display(Name = "Người gửi")]
        public string SenderEmployeeId { get; set; } = string.Empty;

        [RegularExpression("^(Text|Image|File|System)$", ErrorMessage = "{0} không hợp lệ.")]
        [Display(Name = "Loại tin nhắn")]
        public string MessageType { get; set; } = "Text";

        [Required(ErrorMessage = "{0} không được để trống.")]
        [Display(Name = "Nội dung tin nhắn")]
        public string Content { get; set; } = string.Empty;

        public long? ReplyToMessageId { get; set; }
    }

    public sealed class MarkMessageReadRequestDto
    {
        [Range(1, long.MaxValue, ErrorMessage = "{0} phải hợp lệ.")]
        [Display(Name = "Mã tin nhắn")]
        public long MessageId { get; set; }

        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(12)]
        [Display(Name = "Mã nhân viên")]
        public string IdEmployee { get; set; } = string.Empty;
    }
}
