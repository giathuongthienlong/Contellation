// Thay đổi: Bổ sung claims cmp (ActiveCompanyId), cmps (AllowedCompanyIds) và mods (AllowedModules) vào JWT HS256 thuần .NET BCL.
using BLL.Heplers;
using BLL.Interfaces;
using DTO.HRM;
using DTO.Interfaces.Configs;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;

namespace BLL.HRM
{
    public sealed class HrmJwtService : In_HrmJwtService
    {
        private readonly In_JwtOptions _options;
        private readonly byte[] _secretBytes;

        public HrmJwtService(In_JwtOptions options)
        {
            _options = options ?? throw new ArgumentNullException(nameof(options));
            if (string.IsNullOrWhiteSpace(_options.SecretKey) || _options.SecretKey.Length < 32)
                throw new InvalidOperationException("HrmJwtOptions.SecretKey phải có độ dài tối thiểu 32 ký tự để đảm bảo an toàn HS256.");

            _secretBytes = Encoding.UTF8.GetBytes(_options.SecretKey);
        }

        public (string Token, DateTime ExpiresAtUtc) GenerateAccessToken(Guid userId, string username, string? employeeId, IEnumerable<string> roles)
            => GenerateAccessToken(userId, username, employeeId, roles, "CMP_A", new[] { "CMP_A" }, new[] { "HRM" });

        public (string Token, DateTime ExpiresAtUtc) GenerateAccessToken(
            Guid userId,
            string username,
            string? employeeId,
            IEnumerable<string> roles,
            string activeCompanyId,
            IEnumerable<string> allowedCompanyIds,
            IEnumerable<string> allowedModules)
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
                cmp = activeCompanyId,
                cmps = allowedCompanyIds.Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
                mods = allowedModules.Distinct(StringComparer.OrdinalIgnoreCase).ToArray(),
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

                string activeCmp = root.TryGetProperty("cmp", out JsonElement cmpEl) && cmpEl.ValueKind == JsonValueKind.String
                    ? (cmpEl.GetString() ?? "CMP_A")
                    : "CMP_A";

                return new HrmJwtPrincipal
                {
                    UserId = userId,
                    Username = root.TryGetProperty("unique_name", out JsonElement uEl) ? uEl.GetString() ?? string.Empty : string.Empty,
                    EmployeeId = root.TryGetProperty("emp_id", out JsonElement eEl) && eEl.ValueKind == JsonValueKind.String ? eEl.GetString() : null,
                    ActiveCompanyId = activeCmp,
                    AllowedCompanyIds = ReadStringArray(root, "cmps"),
                    AllowedModules = ReadStringArray(root, "mods"),
                    Roles = ReadStringArray(root, "roles"),
                    ExpiresAtUtc = expiresUtc
                };
            }
            catch
            {
                return null;
            }
        }

        private static List<string> ReadStringArray(JsonElement root, string name)
        {
            var list = new List<string>();
            if (root.TryGetProperty(name, out JsonElement arr) && arr.ValueKind == JsonValueKind.Array)
            {
                foreach (JsonElement item in arr.EnumerateArray())
                {
                    string? s = item.GetString();
                    if (!string.IsNullOrWhiteSpace(s)) list.Add(s);
                }
            }
            return list;
        }
    }
}
