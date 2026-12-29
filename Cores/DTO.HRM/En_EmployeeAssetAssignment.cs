// Thêm mới: Thực thể cấp phát tài sản ánh xạ bảng [EmployeeAssetAssignment].
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("EmployeeAssetAssignment", Schema = "dbo", ViewName = "vw_EmployeeAssetDetail")]
    public sealed class En_EmployeeAssetAssignment : En_TenantEntity<int>, In_EmployeeAssetAssignment
    {
        [SqlKey]
        [SqlIdentity]
        public override int Id { get; set; }

        [Required]
        [StringLength(50)]
        public string IdAsset { get; set; } = string.Empty;

        [Required]
        // Sửa: giới hạn 12 ký tự để khớp độ dài khóa [EmployeeInformation].[Id] trong SQL Server.
        [StringLength(12)]
        public string IdEmployee { get; set; } = string.Empty;

        public DateTime AssignedDate { get; set; } = DateTime.Today;
        public DateTime? ExpectedReturnDate { get; set; }
        public DateTime? ReturnedDate { get; set; }

        [StringLength(200)]
        public string? ConditionOnAssign { get; set; }

        [StringLength(200)]
        public string? ConditionOnReturn { get; set; }

        [StringLength(20)]
        public string Status { get; set; } = "Assigned";
    }
}
