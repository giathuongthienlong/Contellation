// Thêm mới: Interface BLL chế độ công theo công ty (A4).
using DTO.Interfaces.HRM;

namespace BLL.Interfaces.HRM
{
    public interface In_WorkRegimeService : In_TenantCrudService<In_WorkRegime, string> { }
}
