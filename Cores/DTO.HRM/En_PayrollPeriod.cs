// Thêm mới: Thực thể kỳ lương ánh xạ bảng [PayrollPeriod].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    [SqlTable("PayrollPeriod", Schema = "dbo")]
    public sealed class En_PayrollPeriod : In_PayrollPeriod
    {
        [SqlKey]
        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(10)]
        [Display(Name = "Mã kỳ lương")]
        public string PeriodId { get; set; } = string.Empty;

        [Range(2000, 2100)]
        public short YearNum { get; set; }

        [Range(1, 12)]
        public byte MonthNum { get; set; }

        public DateTime FromDate { get; set; }
        public DateTime ToDate { get; set; }

        [Range(1, 31)]
        public decimal StandardWorkDays { get; set; } = 26m;

        public string Status { get; set; } = "Draft";
    }
}
