// Thêm mới: Bộ chuyển đổi đọc tệp chấm công CSV/TXT/DAT xuất từ máy chấm công theo cùng chuẩn In_AttendanceDeviceAdapter.
using BLL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;
using System.Globalization;

namespace BLL.HRM.Adapters
{
    public sealed class FileAttendanceDeviceAdapter : In_AttendanceDeviceAdapter
    {
        private static readonly string[] DateFormats =
        {
            "yyyy-MM-dd HH:mm:ss",
            "yyyy-MM-dd HH:mm",
            "yyyy/MM/dd HH:mm:ss",
            "dd/MM/yyyy HH:mm:ss",
            "dd/MM/yyyy HH:mm",
            "dd-MM-yyyy HH:mm:ss",
            "yyyy-MM-ddTHH:mm:ss",
            "yyyyMMddHHmmss"
        };

        public string Protocol => "FileImport";

        public Task<(bool Success, string Message)> TestConnectionAsync(In_AttendanceDevice device, CancellationToken ct = default)
            => Task.FromResult((true, "Bộ nhập tệp CSV/TXT chấm công sẵn sàng hoạt động."));

        public Task<List<In_DevicePunchRecord>> PullPunchesAsync(In_AttendanceDevice device, string? rawFileContent = null, CancellationToken ct = default)
        {
            var records = new List<In_DevicePunchRecord>();
            if (string.IsNullOrWhiteSpace(rawFileContent))
                return Task.FromResult(records);

            string[] lines = rawFileContent.Split(new[] { "\r\n", "\n", "\r" }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string rawLine in lines)
            {
                string line = rawLine.Trim();
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#")) continue;

                char sep = line.Contains('	') ? '	' : (line.Contains(';') ? ';' : ',');
                string[] cols = line.Split(sep).Select(c => c.Trim().Trim('"')).ToArray();
                if (cols.Length < 2) continue;

                // Bỏ qua dòng tiêu đề nếu cột thời gian không phải ngày giờ
                if (!TryParseTime(cols[1], out DateTime punchTime))
                    continue;

                string userId = cols[0];
                if (string.IsNullOrWhiteSpace(userId)) continue;

                string stateRaw = cols.Length >= 3 ? cols[2] : string.Empty;
                string verifyRaw = cols.Length >= 4 ? cols[3] : "FileImport";

                records.Add(new En_DevicePunchRecord
                {
                    DeviceUserId = userId,
                    PunchTime = punchTime,
                    PunchState = NormalizeState(stateRaw),
                    VerifyMode = string.IsNullOrWhiteSpace(verifyRaw) ? "FileImport" : verifyRaw
                });
            }

            return Task.FromResult(records);
        }

        private static bool TryParseTime(string text, out DateTime result)
        {
            if (DateTime.TryParseExact(text.Trim(), DateFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out result))
                return true;
            return DateTime.TryParse(text.Trim(), CultureInfo.InvariantCulture, DateTimeStyles.None, out result);
        }

        private static string NormalizeState(string raw)
        {
            string s = raw.Trim().ToLowerInvariant();
            if (s is "0" or "in" or "checkin" or "check-in" or "vao" or "vào") return "CheckIn";
            if (s is "1" or "out" or "checkout" or "check-out" or "ra") return "CheckOut";
            return "Auto";
        }
    }
}
