// Thêm mới: Thực thể hợp đồng lao động ánh xạ bảng [EmploymentContract].
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("EmploymentContract", Schema = "dbo", ViewName = "vw_EmploymentContractDetail")]
    public sealed class En_EmploymentContract : En_TenantEntity<int>, In_EmploymentContract
    {
        [SqlKey]
        [SqlIdentity]
        public override int Id { get; set; }

        [Required]
        // Sửa: giới hạn 12 ký tự để khớp độ dài khóa [EmployeeInformation].[Id] trong SQL Server.
        [StringLength(12)]
        public string IdEmployee { get; set; } = string.Empty;

        [Required]
        [StringLength(60)]
        public string ContractNumber { get; set; } = string.Empty;

        [Required]
        [StringLength(40)]
        public string ContractType { get; set; } = "FixedTerm";

        public DateTime StartDate { get; set; } = DateTime.Today;
        public DateTime? EndDate { get; set; }

        [Range(0, double.MaxValue)]
        public decimal BaseSalary { get; set; }

        [Range(0, double.MaxValue)]
        public decimal InsuranceSalary { get; set; }

        [StringLength(20)]
        public string ContractStatus { get; set; } = "Active";

        public DateTime? SignedDate { get; set; }

        [Range(1, 365)]
        public int RenewalAlertDays { get; set; } = 30;

        [StringLength(500)]
        public string? Note { get; set; }
    }
}
