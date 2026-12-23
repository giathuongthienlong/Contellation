// Thêm mới: Dịch vụ bảo mật thuần .NET BCL (0 thư viện ngoài) gồm:
//   - PBKDF2-HMAC-SHA512 khớp với [UserManagement].[dbo].[Users]
//   - Phát hành & xác thực JWT HS256 thuần (HMACSHA256 + System.Text.Json + Base64Url)
//   - Ngoại lệ nghiệp vụ chuẩn hóa (HrmBusinessException)
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Contellation.Genaral.Validations;
using DTO.HRM;

namespace BLL.HRM
{
    /// <summary>
    /// Ngoại lệ nghiệp vụ tầng BLL kèm mã HTTP và mã lỗi chuẩn để Middleware chuyển sang ApiResponse.
    /// </summary>
    public sealed class HrmBusinessException : Exception
    {
        public int StatusCode { get; }
        public string ErrorCode { get; }
        public IReadOnlyList<string>? Errors { get; }

        public HrmBusinessException(string message, int statusCode = 400, string errorCode = "BUSINESS_ERROR", IReadOnlyList<string>? errors = null)
            : base(message)
        {
            StatusCode = statusCode;
            ErrorCode = errorCode;
            Errors = errors;
        }
    }

    /// <summary>
    /// Hỗ trợ kiểm tra DTO bằng Contellation.Genaral.Validations.ClassValidator và mã hóa PBKDF2-HMAC-SHA512 thuần .NET BCL.
    /// </summary>
    public static class HrmSecurityHelper
    {
        public const int DefaultIterations = 100_000;
        public const int SaltSizeBytes = 32;
        public const int HashSizeBytes = 64;

        /// <summary>
        /// Kiểm tra hợp lệ DTO bằng <see cref="ClassValidator"/>; ném <see cref="HrmBusinessException"/> (HTTP 400) nếu sai.
        /// </summary>
        public static void EnsureValid(object dto)
        {
            if (dto is null)
                throw new HrmBusinessException("Dữ liệu yêu cầu không được để trống.", 400, "INVALID_PAYLOAD");

            ValidationSummary summary = ClassValidator.Validate(dto);
            if (!summary.IsValid)
            {
                List<string> msgs = summary.Errors.Select(e => e.ErrorMessage).ToList();
                throw new HrmBusinessException(
                    summary.FirstErrorMessage ?? "Dữ liệu đầu vào không hợp lệ.",
                    400,
                    "VALIDATION_ERROR",
                    msgs);
            }
        }

        /// <summary>Tạo salt ngẫu nhiên 32 byte và băm mật khẩu PBKDF2-HMAC-SHA512 (64 byte).</summary>
        public static (byte[] Hash, byte[] Salt, int Iterations) HashPassword(string password, int iterations = DefaultIterations)
        {
            if (string.IsNullOrEmpty(password))
                throw new ArgumentException("Mật khẩu không được rỗng.", nameof(password));

            byte[] salt = RandomNumberGenerator.GetBytes(SaltSizeBytes);
            byte[] hash = ComputePbkdf2(password, salt, iterations);
            return (hash, salt, iterations);
        }

        /// <summary>Tính lại băm PBKDF2-HMAC-SHA512 từ salt có sẵn để đối chiếu với [Users].[PasswordHash].</summary>
        public static byte[] ComputePbkdf2(string password, byte[] salt, int iterations = DefaultIterations)
        {
            return Rfc2898DeriveBytes.Pbkdf2(
                Encoding.UTF8.GetBytes(password),
                salt,
                iterations > 0 ? iterations : DefaultIterations,
                HashAlgorithmName.SHA512,
                HashSizeBytes);
        }

        /// <summary>So sánh mật khẩu theo thời gian hằng (chống timing attack).</summary>
        public static bool VerifyPassword(string password, byte[] expectedHash, byte[] salt, int iterations = DefaultIterations)
        {
            if (expectedHash is null || expectedHash.Length == 0 || salt is null || salt.Length == 0)
                return false;

            byte[] actualHash = ComputePbkdf2(password, salt, iterations);
            return CryptographicOperations.FixedTimeEquals(actualHash, expectedHash);
        }

        /// <summary>Sinh Refresh Token ngẫu nhiên an toàn dạng Base64Url và băm SHA-512 để lưu DB.</summary>
        public static (string RawToken, byte[] TokenHash) GenerateRefreshToken()
        {
            byte[] bytes = RandomNumberGenerator.GetBytes(48);
            string raw = Base64UrlEncode(bytes);
            byte[] hash = HashRefreshToken(raw);
            return (raw, hash);
        }

        public static byte[] HashRefreshToken(string rawToken)
            => SHA512.HashData(Encoding.UTF8.GetBytes(rawToken ?? string.Empty));

        public static string Base64UrlEncode(byte[] input)
            => Convert.ToBase64String(input).TrimEnd('=').Replace('+', '-').Replace('/', '_');

        public static byte[] Base64UrlDecode(string input)
        {
            string s = input.Replace('-', '+').Replace('_', '/');
            int mod = s.Length % 4;
            if (mod == 2) s += "==";
            else if (mod == 3) s += "=";
            else if (mod != 0) throw new FormatException("Chuỗi Base64Url không hợp lệ.");
            return Convert.FromBase64String(s);
        }
    }

    /// <summary>Thông tin danh tính giải mã từ JWT hợp lệ.</summary>
    public sealed class HrmJwtPrincipal
    {
        public Guid UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string? EmployeeId { get; set; }
        public List<string> Roles { get; set; } = new();
        public DateTime ExpiresAtUtc { get; set; }
    }

    /// <summary>
    /// Dịch vụ phát hành và xác thực JWT chuẩn HS256 thuần .NET BCL (0 thư viện ngoài).
    /// </summary>
    public interface In_HrmJwtService
    {
        (string Token, DateTime ExpiresAtUtc) GenerateAccessToken(Guid userId, string username, string? employeeId, IEnumerable<string> roles);
        HrmJwtPrincipal? ValidateAccessToken(string token);
    }

    public sealed class HrmJwtService : In_HrmJwtService
    {
        private readonly HrmJwtOptions _options;
        private readonly byte[] _secretBytes;

        public HrmJwtService(HrmJwtOptions options)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
            if (string.IsNullOrWhiteSpace(_options.SecretKey) || _options.SecretKey.Length < 32)
                throw new InvalidOperationException("HrmJwtOptions.SecretKey phải có độ dài tối thiểu 32 ký tự để đảm bảo an toàn HS256.");

            _secretBytes = Encoding.UTF8.GetBytes(_options.SecretKey);
        }

        public (string Token, DateTime ExpiresAtUtc) GenerateAccessToken(Guid userId, string username, string? employeeId, IEnumerable<string> roles)
        {
            DateTime now = DateTime.UtcNow;
            DateTime exp = now.AddMinutes(Math.Max(5, _options.AccessTokenMinutes));

            string headerJson = JsonSerializer.Serialize(new { alg = "HS256", typ = "JWT" });
            string payloadJson = JsonSerializer.Serialize(new
            {
                sub = userId.ToString(),
                unique_name = username,
                emp_id = employeeId,
                roles = roles.ToArray(),
                iss = _options.Issuer,
                aud = _options.Audience,
                iat = new DateTimeOffset(now).ToUnixTimeSeconds(),
                exp = new DateTimeOffset(exp).ToUnixTimeSeconds()
            });

            string headerEncoded = HrmSecurityHelper.Base64UrlEncode(Encoding.UTF8.GetBytes(headerJson));
            string payloadEncoded = HrmSecurityHelper.Base64UrlEncode(Encoding.UTF8.GetBytes(payloadJson));
            string signingInput = $"{headerEncoded}.{payloadEncoded}";

            using HMACSHA256 hmac = new(_secretBytes);
            byte[] signature = hmac.ComputeHash(Encoding.UTF8.GetBytes(signingInput));
            string sigEncoded = HrmSecurityHelper.Base64UrlEncode(signature);

            return ($"{signingInput}.{sigEncoded}", exp);
        }

        public HrmJwtPrincipal? ValidateAccessToken(string token)
        {
            if (string.IsNullOrWhiteSpace(token)) return null;

            string[] parts = token.Split('.');
            if (parts.Length != 3) return null;

            try
            {
                string signingInput = $"{parts[0]}.{parts[1]}";
                using HMACSHA256 hmac = new(_secretBytes);
                byte[] expectedSig = hmac.ComputeHash(Encoding.UTF8.GetBytes(signingInput));
                byte[] actualSig = HrmSecurityHelper.Base64UrlDecode(parts[2]);

                if (!CryptographicOperations.FixedTimeEquals(expectedSig, actualSig))
                    return null;

                byte[] payloadBytes = HrmSecurityHelper.Base64UrlDecode(parts[1]);
                using JsonDocument doc = JsonDocument.Parse(payloadBytes);
                JsonElement root = doc.RootElement;

                if (!root.TryGetProperty("exp", out JsonElement expEl)) return null;
                DateTime expiresUtc = DateTimeOffset.FromUnixTimeSeconds(expEl.GetInt64()).UtcDateTime;
                if (expiresUtc <= DateTime.UtcNow) return null;

                if (root.TryGetProperty("iss", out JsonElement issEl) &&
                    !string.Equals(issEl.GetString(), _options.Issuer, StringComparison.Ordinal))
                    return null;

                if (root.TryGetProperty("aud", out JsonElement audEl) &&
                    !string.Equals(audEl.GetString(), _options.Audience, StringComparison.Ordinal))
                    return null;

                if (!root.TryGetProperty("sub", out JsonElement subEl) || !Guid.TryParse(subEl.GetString(), out Guid userId))
                    return null;

                List<string> roles = new();
                if (root.TryGetProperty("roles", out JsonElement rolesEl) && rolesEl.ValueKind == JsonValueKind.Array)
                {
                    foreach (JsonElement r in rolesEl.EnumerateArray())
                    {
                        string? val = r.GetString();
                        if (!string.IsNullOrWhiteSpace(val)) roles.Add(val);
                    }
                }

                return new HrmJwtPrincipal
                {
                    UserId = userId,
                    Username = root.TryGetProperty("unique_name", out JsonElement uEl) ? uEl.GetString() ?? string.Empty : string.Empty,
                    EmployeeId = root.TryGetProperty("emp_id", out JsonElement eEl) && eEl.ValueKind == JsonValueKind.String ? eEl.GetString() : null,
                    Roles = roles,
                    ExpiresAtUtc = expiresUtc
                };
            }
            catch
            {
                return null;
            }
        }
    }
}
