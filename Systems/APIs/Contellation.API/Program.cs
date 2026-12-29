// Thay đổi: Đăng ký toàn bộ tầng DAL/BLL cho HRM & UserManagement, middleware xử lý lỗi chuẩn ApiResponse<T>,
// middleware xác thực JWT thuần .NET BCL (HS256) và cấu hình Swagger Bearer token.
using BLL.Services;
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

            // Bổ sung cấu hình CORS theo appsettings (ContellationCors) để khớp với app.UseCors("ContellationCors").
            string[] allowedOrigins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>() ?? new[] { "https://localhost:5001", "http://localhost:5000" };
            builder.Services.AddCors(opt => opt.AddPolicy("ContellationCors", p => p.WithOrigins(allowedOrigins).AllowAnyHeader().AllowAnyMethod()));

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
            if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
}
app.UseHttpsRedirection();
app.UseCors("ContellationCors");
app.UseMiddleware<HrmExceptionMiddleware>();
app.UseMiddleware<LoginRateLimitMiddleware>();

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
