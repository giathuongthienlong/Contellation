// Thêm mới: Service nghiệp vụ TrainingCourse kế thừa TenantCrudServiceBase.
using BLL.Interfaces.Caching;
using BLL.Interfaces.HRM;
using BLL.Services;
using DAL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;

namespace BLL.HRM
{
    public sealed class TrainingCourseService : TenantCrudServiceBase<In_TrainingCourse, string>, In_TrainingCourseService
    {
        protected override string CacheScope => "hrm_trainingcourse";
        public TrainingCourseService(In_TrainingCourseRepository repo, In_CacheService cache) : base(repo, cache) { }
    }
}
