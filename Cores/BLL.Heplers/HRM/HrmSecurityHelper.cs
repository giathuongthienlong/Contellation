using BLL.Exceptions;
using Contellation.Genaral.Validations;
using System.Security.Cryptography;
using System.Text;

namespace BLL.Heplers
{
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
}
