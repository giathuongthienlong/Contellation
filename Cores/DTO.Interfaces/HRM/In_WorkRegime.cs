// Thêm mới: Interface chế độ công theo công ty (A4).
using DTO.Interfaces.Base;

namespace DTO.Interfaces.HRM
{
    public interface In_WorkRegime : In_TenantEntity<string>
    {
        string RegimeCode { get; set; }
        string DisplayName { get; set; }
        decimal StandardHoursPerDay { get; set; }
        decimal StandardDaysPerMonth { get; set; }
        int AllowedLateMinutes { get; set; }
        int AllowedEarlyLeaveMinutes { get; set; }
        string WorkDaysOfWeek { get; set; }
        string? Description { get; set; }
        bool IsDefault { get; set; }
    }
}
