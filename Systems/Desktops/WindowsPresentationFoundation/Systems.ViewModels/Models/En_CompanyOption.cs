// Thêm mới: Thực thể mục chọn công ty trong ComboBox đa công ty (01.1 Login & 01.2 Shell).
using Systems.Interfaces;

namespace Systems.ViewModels.Models
{
    /// <summary>
    /// Mục chọn công ty cho giao diện đa công ty (Tổng công ty A, Công ty con AB, AC...).
    /// </summary>
    public sealed class En_CompanyOption : In_CompanyOption
    {
        public string CompanyId { get; set; } = string.Empty;
        public string CompanyCode { get; set; } = string.Empty;
        public string DisplayName { get; set; } = string.Empty;
        public string LoginDisplayText { get; set; } = string.Empty;
        public string ShellDisplayText { get; set; } = string.Empty;

        public override string ToString() => LoginDisplayText;
    }
}
