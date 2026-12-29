// Thêm mới: Thực thể tài khoản ngân hàng nhân sự ánh xạ bảng [EmployeeBankAccount] (A6).
using Contellation.General.Interfaces.Server;
using DTO.Abstract;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("EmployeeBankAccount", Schema = "dbo", ViewName = "vw_EmployeeBankAccountDetail")]
    public sealed class En_EmployeeBankAccount : En_TenantEntity<int>, In_EmployeeBankAccount
    {
        [SqlKey]
        [SqlIdentity]
        public override int Id { get; set; }

        [Required]
        [StringLength(12)]
        public string IdEmployee { get; set; } = string.Empty;

        [Required]
        [StringLength(120)]
        public string BankName { get; set; } = string.Empty;

        [StringLength(30)]
        public string? BankCode { get; set; }

        [StringLength(120)]
        public string? BranchName { get; set; }

        [Required]
        [StringLength(40)]
        public string AccountNumber { get; set; } = string.Empty;

        [Required]
        [StringLength(120)]
        public string AccountHolderName { get; set; } = string.Empty;

        public bool IsPrimary { get; set; }

        [StringLength(300)]
        public string? Note { get; set; }
    }
}
