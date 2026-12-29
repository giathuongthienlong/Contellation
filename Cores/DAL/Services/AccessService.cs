using DAL.AccessWrappers;
using DAL.HRM;
using DAL.Interfaces;
using DAL.UM;
using Microsoft.Extensions.DependencyInjection;

namespace DAL.Services
{
    /// <summary>
    /// Provides extension methods for configuring access-related services in the dependency injection container.
    /// </summary>
    public static class AccessService
    {
        /// <summary>
        /// Adds application services to the specified IServiceCollection.
        /// </summary>
        /// <param name="services">The IServiceCollection to add services to.</param>
        public static void ConfigureServices(this IServiceCollection services)
        {
            services.AddSingleton<In_HrmDbContext, HrmDbContext>();
            services.AddScoped<In_UserManagementRepository, UserManagementRepository>();
            services.AddScoped<In_EmployeeRepository, EmployeeRepository>();
            services.AddScoped<In_ShiftAttendanceRepository, ShiftAttendanceRepository>();
            services.AddScoped<In_TodoTaskRepository, TodoTaskRepository>();
            services.AddScoped<In_PayrollKpiRepository, PayrollKpiRepository>();
            services.AddScoped<In_ChatRepository, ChatRepository>();
        }
    }
}
