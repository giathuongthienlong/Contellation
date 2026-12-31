// Thêm mới: Phường/Xã/Đặc khu mới trực thuộc Tỉnh/Thành phố, không còn cấp Quận/Huyện.
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;

namespace DTO.HRM
{
    /// <summary>Phường, xã hoặc đặc khu theo địa giới hành chính từ 01/07/2025.</summary>
    [SqlTable("VnWard2025", Schema = "dbo")]
    public sealed class En_VnWard2025 : En_VnAdminUnit, In_VnWard2025
    {
        /// <summary>Mã Tỉnh/Thành phố mới chứa đơn vị này.</summary>
        public int ProvinceId { get; set; }
    }
}
