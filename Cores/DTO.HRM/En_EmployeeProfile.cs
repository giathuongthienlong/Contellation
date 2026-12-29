// Thêm mới: Thực thể hồ sơ nhân sự tổng hợp kế thừa En_UpdateEmployeeRequest ánh xạ từ [vw_EmployeeProfile].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;

namespace DTO.HRM
{
    [SqlTable("EmployeeInformation", Schema = "dbo", ViewName = "vw_EmployeeProfile")]
    public sealed class En_EmployeeProfile : En_UpdateEmployeeRequest, In_EmployeeProfile
    {
        [SqlKey]
        [SqlColumn("IdEmployee", ReadOnly = true)]
        public string IdEmployee { get; set; } = string.Empty;

        public Guid? UserId { get; set; }
        public DateTime? HireDate { get; set; }

        [SqlColumn("DepartmentName", ReadOnly = true)]
        public string? DepartmentName { get; set; }

        [SqlColumn("PositionName", ReadOnly = true)]
        public string? PositionName { get; set; }

        [SqlColumn("JobTitle", ReadOnly = true)]
        public string? JobTitle { get; set; }

        [SqlColumn("PositionLevel", ReadOnly = true)]
        public byte? PositionLevel { get; set; }

        [SqlColumn("LevelSalaryName", ReadOnly = true)]
        public string? LevelSalaryName { get; set; }

        [SqlColumn("DirectManagerName", ReadOnly = true)]
        public string? DirectManagerName { get; set; }

        [SqlColumn("PersonalPhone", ReadOnly = true)]
        public string? PersonalPhone { get; set; }

        [SqlColumn("WorkPhone", ReadOnly = true)]
        public string? WorkPhone { get; set; }

        [SqlColumn("PersonalEmail", ReadOnly = true)]
        public string? PersonalEmail { get; set; }

        [SqlColumn("WorkEmail", ReadOnly = true)]
        public string? WorkEmail { get; set; }

        [SqlColumn("PrimaryAddressType", ReadOnly = true)]
        public string? PrimaryAddressType { get; set; }

        [SqlColumn("PrimaryAddress", ReadOnly = true)]
        public string? PrimaryAddress { get; set; }

        [SqlIgnore]
        public new string? UpdateBy { get => base.UpdateBy; set => base.UpdateBy = value; }

        [SqlIgnore]
        public new DateTime? UpdateTime { get => base.UpdateTime; set => base.UpdateTime = value; }
    }
}
