// Thêm mới: Phạm vi hiển thị dữ liệu đa công ty (Self: chỉ công ty được gán; IncludeSubsidiaries: bao gồm toàn bộ công ty con).
namespace DTO.Enums
{
    public enum E_CompanyAccessScope
    {
        Self = 0,
        IncludeSubsidiaries = 1
    }
}
