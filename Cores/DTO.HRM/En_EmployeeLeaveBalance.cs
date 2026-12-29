// Thêm mới: Thực thể số dư phép năm ánh xạ bảng [EmployeeLeaveBalance] (A5).
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("EmployeeLeaveBalance", Schema = "dbo", ViewName = "vw_EmployeeLeaveBalanceDetail")]
    public sealed class En_EmployeeLeaveBalance : En_TenantEntity<int>, In_EmployeeLeaveBalance
    {
        [SqlKey]
        [SqlIdentity]
        public override int Id { get; set; }

        [Required]
        [StringLength(12)]
        public string IdEmployee { get; set; } = string.Empty;

        [Required]
        [StringLength(10)]
        public string LeaveTypeId { get; set; } = "AL";

        [Range(2000, 2100)]
        public int LeaveYear { get; set; } = DateTime.Today.Year;

        [Range(0, 365)]
        public decimal EntitlementDays { get; set; } = 12m;

        [Range(0, 365)]
        public decimal CarriedOverDays { get; set; }

        [Range(0, 365)]
        public decimal UsedDays { get; set; }

        public decimal RemainingDays { get; set; } = 12m;

        [StringLength(300)]
        public string? Note { get; set; }
    }
}
