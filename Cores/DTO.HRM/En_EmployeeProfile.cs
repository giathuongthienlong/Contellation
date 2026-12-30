// Thêm mới: Thực thể hồ sơ nhân sự tổng hợp kế thừa En_UpdateEmployeeRequest ánh xạ từ [vw_EmployeeProfile].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;

namespace DTO.HRM
{
    [SqlTable("EmployeeInformation", Schema = "dbo", ViewName = "vw_EmployeeProfile")]
    public sealed class En_EmployeeProfile : En_UpdateEmployeeRequest, In_EmployeeProfile
    {
        [SqlKey]
        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.
        [SqlColumn("IdEmployee", ReadOnly = true, ViewOnly = true)]
        public string IdEmployee { get; set; } = string.Empty;

        public Guid? UserId { get; set; }
        public DateTime? HireDate { get; set; }

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        [SqlColumn("DepartmentName", ReadOnly = true, ViewOnly = true)]
        public string? DepartmentName { get; set; }

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        [SqlColumn("PositionName", ReadOnly = true, ViewOnly = true)]
        public string? PositionName { get; set; }

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        [SqlColumn("JobTitle", ReadOnly = true, ViewOnly = true)]
        public string? JobTitle { get; set; }

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        [SqlColumn("PositionLevel", ReadOnly = true, ViewOnly = true)]
        public byte? PositionLevel { get; set; }

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        [SqlColumn("LevelSalaryName", ReadOnly = true, ViewOnly = true)]
        public string? LevelSalaryName { get; set; }

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        [SqlColumn("DirectManagerName", ReadOnly = true, ViewOnly = true)]
        public string? DirectManagerName { get; set; }

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        [SqlColumn("PersonalPhone", ReadOnly = true, ViewOnly = true)]
        public string? PersonalPhone { get; set; }

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        [SqlColumn("WorkPhone", ReadOnly = true, ViewOnly = true)]
        public string? WorkPhone { get; set; }

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        [SqlColumn("PersonalEmail", ReadOnly = true, ViewOnly = true)]
        public string? PersonalEmail { get; set; }

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        [SqlColumn("WorkEmail", ReadOnly = true, ViewOnly = true)]
        public string? WorkEmail { get; set; }

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        [SqlColumn("PrimaryAddressType", ReadOnly = true, ViewOnly = true)]
        public string? PrimaryAddressType { get; set; }

        // Sửa: Cột này chỉ có trong View; đọc bảng gốc sẽ trả về NULL.

        [SqlColumn("PrimaryAddress", ReadOnly = true, ViewOnly = true)]
        public string? PrimaryAddress { get; set; }

        [SqlIgnore]
        public new string? UpdateBy { get => base.UpdateBy; set => base.UpdateBy = value; }

        [SqlIgnore]
        public new DateTime? UpdateTime { get => base.UpdateTime; set => base.UpdateTime = value; }
    }
}
