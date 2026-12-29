// Thêm mới: Service nghiệp vụ TrainingEnrollment kế thừa TenantCrudServiceBase.
using BLL.Interfaces.Caching;
using BLL.Interfaces.HRM;
using BLL.Services;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.HRM
{
    public sealed class TrainingEnrollmentService : TenantCrudServiceBase<In_TrainingEnrollment, int>, In_TrainingEnrollmentService
    {
        protected override string CacheScope => "hrm_trainingenrollment";
        public TrainingEnrollmentService(In_TrainingEnrollmentRepository repo, In_CacheService cache) : base(repo, cache) { }
    }
}
