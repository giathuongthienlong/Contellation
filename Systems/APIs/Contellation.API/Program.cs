// Thay đổi: Đăng ký toàn bộ tầng DAL/BLL cho HRM & UserManagement, middleware xử lý lỗi chuẩn ApiResponse<T>,
// middleware xác thực JWT thuần .NET BCL (HS256) và cấu hình Swagger Bearer token.
using BLL.HRM;
using Contellation.API.Middleware;
using DAL.HRM;
using DTO.HRM;
using Microsoft.OpenApi.Models;

namespace Contellation.API
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Đọc cấu hình CSDL [HRM] + [UserManagement] và cấu hình JWT (ưu tiên biến môi trường / UserSecrets).
            HrmDatabaseOptions dbOptions = builder.Configuration.GetSection("HrmDatabases").Get<HrmDatabaseOptions>() ?? new HrmDatabaseOptions();
            HrmJwtOptions jwtOptions = builder.Configuration.GetSection("HrmJwt").Get<HrmJwtOptions>() ?? new HrmJwtOptions();

            builder.Services.AddSingleton(dbOptions);
            builder.Services.AddSingleton(jwtOptions);

            // Đăng ký DAL (sử dụng Contellation.Genaral.Servers thuần .NET).
            builder.Services.AddSingleton<In_HrmDbContext, HrmDbContext>();
            builder.Services.AddScoped<In_UserManagementRepository, UserManagementRepository>();
            builder.Services.AddScoped<In_EmployeeRepository, EmployeeRepository>();
            builder.Services.AddScoped<In_ShiftAttendanceRepository, ShiftAttendanceRepository>();
            builder.Services.AddScoped<In_TodoTaskRepository, TodoTaskRepository>();
            builder.Services.AddScoped<In_PayrollKpiRepository, PayrollKpiRepository>();
            builder.Services.AddScoped<In_ChatRepository, ChatRepository>();

            // Đăng ký BLL (bảo mật PBKDF2/JWT HS256 thuần BCL + kiểm tra DTO bằng ClassValidator).
            builder.Services.AddSingleton<In_HrmJwtService, HrmJwtService>();
            builder.Services.AddScoped<In_AuthService, AuthService>();
            builder.Services.AddScoped<In_EmployeeService, EmployeeService>();
            builder.Services.AddScoped<In_ShiftAttendanceService, ShiftAttendanceService>();
            builder.Services.AddScoped<In_TodoTaskService, TodoTaskService>();
            builder.Services.AddScoped<In_PayrollKpiService, PayrollKpiService>();
            builder.Services.AddScoped<In_ChatService, ChatService>();

            builder.Services.AddControllers();
            builder.Services.AddEndpointsApiExplorer();
            builder.Services.AddSwaggerGen(c =>
            {
                c.SwaggerDoc("v1", new OpenApiInfo { Title = "Contellation HRM API", Version = "v1" });
                c.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
                {
                    Name = "Authorization",
                    Type = SecuritySchemeType.Http,
                    Scheme = "bearer",
                    BearerFormat = "JWT",
                    In = ParameterLocation.Header,
                    Description = "Nhập Access Token JWT nhận được từ POST /api/hrm/auth/login"
                });
                c.AddSecurityRequirement(new OpenApiSecurityRequirement
                {
                    {
                        new OpenApiSecurityScheme
                        {
                            Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
                        },
                        Array.Empty<string>()
                    }
                });
            });

            var app = builder.Build();

            // Middleware xử lý ngoại lệ toàn cục trả về ApiResponse<object> thống nhất.
            app.UseMiddleware<HrmExceptionMiddleware>();

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            app.UseHttpsRedirection();

            // Middleware xác thực JWT HS256 thuần .NET BCL.
            app.UseMiddleware<HrmJwtMiddleware>();
            app.UseAuthorization();

            app.MapControllers();
            app.Run();
        }
    }
}
