// Thêm mới: Repository phân hệ CandidateApplication sử dụng 100% bộ tự sinh truy vấn SQL tham số hóa và lọc đa công ty.
using DAL.AccessWrappers;
using DAL.Interfaces;
using DAL.Interfaces.Access;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace DAL.HRM
{
    public sealed class CandidateApplicationRepository : TenantRepositoryBase<In_CandidateApplication, En_CandidateApplication, int>, In_CandidateApplicationRepository
    {
        public CandidateApplicationRepository(In_HrmDbContext db) : base(db) { }
    }
}
