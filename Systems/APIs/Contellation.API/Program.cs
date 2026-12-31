// Thay đổi: Đăng ký toàn bộ tầng DAL/BLL cho HRM & UserManagement, middleware xử lý lỗi chuẩn ApiResponse<T>,
// middleware xác thực JWT thuần .NET BCL (HS256) và cấu hình Swagger Bearer token.
using BLL.Services;
using Contellation.API.Extensions.Response;
using Contellation.API.Middleware;
using DAL.Services;
using DTO.Configs;
using DTO.HRM;
using DTO.Interfaces;
using DTO.Interfaces.Configs;
using Microsoft.OpenApi.Models;

namespace Contellation.API
{
    public class Program
    {
        public static void Main(string[] args)
        {
            var builder = WebApplication.CreateBuilder(args);

            // Đọc cấu hình CSDL [HRM] + [UserManagement] và cấu hình JWT (ưu tiên biến môi trường / UserSecrets).
            //HrmDatabaseOptions dbOptions = builder.Configuration.GetSection("HrmDatabases").Get<HrmDatabaseOptions>() ?? new HrmDatabaseOptions();
            In_DatabaseOptions dbOptions = builder.Configuration.GetSection("HrmDatabases").Get<En_DatabaseOptions>() ?? new En_DatabaseOptions();
            //HrmJwtOptions jwtOptions = builder.Configuration.GetSection("HrmJwt").Get<HrmJwtOptions>() ?? new HrmJwtOptions();
            In_JwtOptions jwtOptions = builder.Configuration.GetSection("HrmJwt").Get<En_JwtOptions>() ?? new En_JwtOptions();

            builder.Services.AddSingleton(dbOptions);
            builder.Services.AddSingleton(jwtOptions);

            // Đăng ký DAL (sử dụng Contellation.Genaral.Servers thuần .NET).
            AccessService.ConfigureServices(builder.Services);
            // Đăng ký BLL (bảo mật PBKDF2/JWT HS256 thuần BCL + kiểm tra DTO bằng ClassValidator).
            HandleService.ConfigureServices(builder.Services);
#if CONTELLATION_CORE_HRM
            // Thêm mới: Kích hoạt tiến trình nền tự động đồng bộ máy chấm công theo lịch.
            builder.Services.AddHostedService<Contellation.API.HRM.Services.AttendanceDeviceAutoSyncWorker>();
#endif

            // Bổ sung cấu hình CORS theo appsettings (ContellationCors) để khớp với app.UseCors("ContellationCors").
            string[] allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? new[] { "https://localhost:5001", "http://localhost:5000" };
            builder.Services.AddCors(opt => opt.AddPolicy("ContellationCors", p => p.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));

            // Sửa: Đăng ký DtoInterfaceJsonConverterFactory để System.Text.Json trên .NET 6 tuần tự hóa đủ thuộc tính kế thừa của interface DTO (DisplayName, EmploymentStatus...).
            builder.Services.AddControllers().AddJsonOptions(opt =>
            {
                opt.JsonSerializerOptions.Converters.Add(new DtoInterfaceJsonConverterFactory());
            });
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

            // Sửa: Chỉ bật HSTS và chuyển hướng HTTPS ở môi trường không phải Development (và bỏ lời gọi UseHttpsRedirection trùng lặp).
            // Nguyên nhân: Khi chạy từ Visual Studio với launchSettings.json (http://localhost:5108 + https://localhost:7163),
            // UseHttpsRedirection trả về 307 sang HTTPS khiến HttpClient của WPF tự xóa header Authorization: Bearer và gây lỗi 401 ở mọi API sau khi đăng nhập.
            if (!app.Environment.IsDevelopment())
            {
                app.UseHsts();
                app.UseHttpsRedirection();
            }

            // Middleware xử lý ngoại lệ toàn cục trả về ApiResponse<object> thống nhất.
            app.UseCors("ContellationCors");
            app.UseMiddleware<HrmExceptionMiddleware>();
            app.UseMiddleware<LoginRateLimitMiddleware>();

            if (app.Environment.IsDevelopment())
            {
                app.UseSwagger();
                app.UseSwaggerUI();
            }

            // Middleware xác thực JWT HS256 thuần .NET BCL.
            app.UseMiddleware<HrmJwtMiddleware>();
            app.UseAuthorization();

            app.MapControllers();
            app.Run();
        }
    }
}
