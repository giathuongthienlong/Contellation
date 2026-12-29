// Thêm mới: Thực thể yêu cầu tính KPI theo kỳ (lớp nền cho En_CalculatePayrollRequest).
using DTO.Interfaces.HRM;
using System.ComponentModel.DataAnnotations;

namespace DTO.HRM
{
    public class En_CalculateKpiRequest : In_PeriodEmployeeRequest
    {
        [Required(ErrorMessage = "{0} không được để trống.")]
        [StringLength(10)]
        [Display(Name = "Mã kỳ lương")]
        public string PeriodId { get; set; } = string.Empty;

        [StringLength(12)]
        public string? IdEmployee { get; set; }
    }
}
