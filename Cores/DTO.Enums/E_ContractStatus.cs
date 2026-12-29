// Thêm mới: Trạng thái vòng đời Hợp đồng lao động (hỗ trợ cảnh báo sắp hết hạn và gia hạn).
namespace DTO.Enums
{
    public enum E_ContractStatus
    {
        Draft = 0,
        Active = 1,
        ExpiringSoon = 2,
        Expired = 3,
        Terminated = 4,
        Renewed = 5
    }
}
