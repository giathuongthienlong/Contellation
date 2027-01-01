// Thêm mới: Tỉnh/Thành phố mới, kế thừa dữ liệu chung và ánh xạ sang bảng riêng [VnProvince2025].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;

namespace DTO.HRM
{
    /// <summary>Tỉnh/Thành phố theo địa giới hành chính từ 01/07/2025.</summary>
    [SqlTable("VnProvince2025", Schema = "dbo")]
    public sealed class En_VnProvince2025 : En_VnProvince, In_VnProvince2025
    {
    }
}
