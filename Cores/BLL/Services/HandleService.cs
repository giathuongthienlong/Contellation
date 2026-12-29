using BLL.Authentication;
using BLL.HRM;
using BLL.Interfaces;
using Microsoft.Extensions.DependencyInjection;

namespace BLL.Services
{
    /// <summary>
    /// Provides extension methods for configuring application services.
    /// </summary>
    public static class HandleService
    {
        /// <summary>
        /// Adds application services to the specified service collection.
        /// </summary>
        /// <param name="services">The service collection to add services to.</param>
        public static void ConfigureServices(this IServiceCollection services)
        {
            //services.AddSingleton<In_Repository, Repository>();

            services.AddSingleton<In_HrmJwtService, HrmJwtService>();
            services.AddScoped<In_AuthService, AuthService>();
            services.AddScoped<In_EmployeeService, EmployeeService>();
            services.AddScoped<In_ShiftAttendanceService, ShiftAttendanceService>();
            services.AddScoped<In_TodoTaskService, TodoTaskService>();
            services.AddScoped<In_PayrollKpiService, PayrollKpiService>();
            services.AddScoped<In_ChatService, ChatService>();
        }
    }
}
