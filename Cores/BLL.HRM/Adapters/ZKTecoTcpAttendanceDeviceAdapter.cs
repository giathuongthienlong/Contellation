// Thêm mới: Trình điều khiển máy chấm công ZKTeco qua giao thức TCP cổng 4370 thuần .NET BCL (không dùng SDK hay NuGet ngoài).
using BLL.Interfaces.HRM;
using DTO.HRM;
using DTO.Interfaces.HRM;
using System.Buffers.Binary;
using System.Net.Sockets;
using System.Text;

namespace BLL.HRM.Adapters
{
    public sealed class ZKTecoTcpAttendanceDeviceAdapter : In_AttendanceDeviceAdapter
    {
        private const ushort CmdConnect = 1000;
        private const ushort CmdExit = 1001;
        private const ushort CmdAuth = 1102;
        private const ushort CmdAttLogRrq = 13;
        private const ushort CmdPrepareData = 1500;
        private const ushort CmdData = 1501;
        private const ushort CmdFreeData = 1502;
        private const ushort CmdAckOk = 2000;
        private const ushort CmdAckData = 2002;
        private const ushort CmdAckUnauth = 2005;

        private static readonly byte[] TcpMagic = { 0x50, 0x50, 0x82, 0x7D };

        public string Protocol => "ZKTeco";

        public async Task<(bool Success, string Message)> TestConnectionAsync(In_AttendanceDevice device, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(device.IpAddress))
                return (false, "Chưa cấu hình địa chỉ IP máy chấm công.");

            int port = device.Port > 0 ? device.Port : 4370;
            try
            {
                using var tcp = new TcpClient();
                using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
                timeoutCts.CancelAfter(TimeSpan.FromSeconds(5));
                await tcp.ConnectAsync(device.IpAddress.Trim(), port, timeoutCts.Token).ConfigureAwait(false);

                using NetworkStream stream = tcp.GetStream();
                var (ok, sessionId, replyId, err) = await ConnectAndAuthAsync(stream, device.CommKey, timeoutCts.Token).ConfigureAwait(false);
                if (!ok)
                    return (false, err ?? "Máy chấm công từ chối kết nối ZKTeco.");

                await SendPacketAsync(stream, CmdExit, sessionId, (ushort)(replyId + 1), Array.Empty<byte>(), timeoutCts.Token).ConfigureAwait(false);
                return (true, $"Kết nối ZKTeco thành công ({device.IpAddress}:{port}, phiên #{sessionId}).");
            }
            catch (Exception ex)
            {
                return (false, $"Không kết nối được máy chấm công {device.IpAddress}:{port} — {ex.Message}");
            }
        }

        public async Task<List<In_DevicePunchRecord>> PullPunchesAsync(In_AttendanceDevice device, string? rawFileContent = null, CancellationToken ct = default)
        {
            if (string.IsNullOrWhiteSpace(device.IpAddress))
                throw new InvalidOperationException("Chưa cấu hình địa chỉ IP máy chấm công.");

            int port = device.Port > 0 ? device.Port : 4370;
            using var tcp = new TcpClient();
            using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            timeoutCts.CancelAfter(TimeSpan.FromSeconds(15));
            await tcp.ConnectAsync(device.IpAddress.Trim(), port, timeoutCts.Token).ConfigureAwait(false);

            using NetworkStream stream = tcp.GetStream();
            var (ok, sessionId, replyId, err) = await ConnectAndAuthAsync(stream, device.CommKey, timeoutCts.Token).ConfigureAwait(false);
            if (!ok)
                throw new InvalidOperationException(err ?? "Không thể xác thực với máy chấm công ZKTeco.");

            try
            {
                replyId++;
                await SendPacketAsync(stream, CmdAttLogRrq, sessionId, replyId, Array.Empty<byte>(), timeoutCts.Token).ConfigureAwait(false);
                var (cmd, _, _, payload) = await ReceivePacketAsync(stream, timeoutCts.Token).ConfigureAwait(false);

                byte[] rawLogBytes;
                if (cmd == CmdAckData || cmd == CmdAckOk)
                {
                    rawLogBytes = payload;
                }
                else if (cmd == CmdPrepareData)
                {
                    int expectedSize = payload.Length >= 4 ? BinaryPrimitives.ReadInt32LittleEndian(payload.AsSpan(0, 4)) : 0;
                    using var ms = new MemoryStream();
                    while (expectedSize <= 0 || ms.Length < expectedSize)
                    {
                        var (dataCmd, _, _, chunk) = await ReceivePacketAsync(stream, timeoutCts.Token).ConfigureAwait(false);
                        if (dataCmd == CmdData || dataCmd == CmdAckData)
                        {
                            ms.Write(chunk, 0, chunk.Length);
                            if (expectedSize <= 0) break;
                        }
                        else if (dataCmd == CmdAckOk)
                        {
                            break;
                        }
                        else
                        {
                            break;
                        }
                    }
                    // Gửi lệnh giải phóng bộ đệm dữ liệu trên máy chấm công
                    replyId++;
                    await SendPacketAsync(stream, CmdFreeData, sessionId, replyId, Array.Empty<byte>(), timeoutCts.Token).ConfigureAwait(false);
                    rawLogBytes = ms.ToArray();
                }
                else
                {
                    rawLogBytes = Array.Empty<byte>();
                }

                return ParseAttendancePayload(rawLogBytes);
            }
            finally
            {
                try
                {
                    await SendPacketAsync(stream, CmdExit, sessionId, (ushort)(replyId + 1), Array.Empty<byte>(), CancellationToken.None).ConfigureAwait(false);
                }
                catch
                {
                    // Bỏ qua lỗi khi đóng phiên thiết bị.
                }
            }
        }

        private static async Task<(bool Ok, ushort SessionId, ushort ReplyId, string? Error)> ConnectAndAuthAsync(NetworkStream stream, int commKey, CancellationToken ct)
        {
            await SendPacketAsync(stream, CmdConnect, 0, 0, Array.Empty<byte>(), ct).ConfigureAwait(false);
            var (cmd, sessionId, replyId, _) = await ReceivePacketAsync(stream, ct).ConfigureAwait(false);
            if (cmd == CmdAckOk)
                return (true, sessionId, replyId, null);

            if (cmd == CmdAckUnauth)
            {
                byte[] authPayload = MakeCommKey(commKey, sessionId);
                replyId++;
                await SendPacketAsync(stream, CmdAuth, sessionId, replyId, authPayload, ct).ConfigureAwait(false);
                var (authCmd, authSession, authReply, _) = await ReceivePacketAsync(stream, ct).ConfigureAwait(false);
                if (authCmd == CmdAckOk)
                    return (true, authSession, authReply, null);
                return (false, 0, 0, "Sai mã kết nối (CommKey) trên máy chấm công ZKTeco.");
            }

            return (false, 0, 0, $"Phản hồi không mong đợi từ máy chấm công (mã lệnh {cmd}).");
        }

        private static async Task SendPacketAsync(NetworkStream stream, ushort command, ushort sessionId, ushort replyId, byte[] data, CancellationToken ct)
        {
            int zkLen = 8 + data.Length;
            byte[] packet = new byte[8 + zkLen];
            Buffer.BlockCopy(TcpMagic, 0, packet, 0, 4);
            BinaryPrimitives.WriteInt32LittleEndian(packet.AsSpan(4, 4), zkLen);

            BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(8, 2), command);
            BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(10, 2), 0);
            BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(12, 2), sessionId);
            BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(14, 2), replyId);
            if (data.Length > 0)
                Buffer.BlockCopy(data, 0, packet, 16, data.Length);

            ushort checksum = CalculateChecksum(packet.AsSpan(8, zkLen));
            BinaryPrimitives.WriteUInt16LittleEndian(packet.AsSpan(10, 2), checksum);

            await stream.WriteAsync(packet, 0, packet.Length, ct).ConfigureAwait(false);
            await stream.FlushAsync(ct).ConfigureAwait(false);
        }

        private static async Task<(ushort Command, ushort SessionId, ushort ReplyId, byte[] Payload)> ReceivePacketAsync(NetworkStream stream, CancellationToken ct)
        {
            byte[] tcpHeader = await ReadExactAsync(stream, 8, ct).ConfigureAwait(false);
            if (tcpHeader[0] != TcpMagic[0] || tcpHeader[1] != TcpMagic[1] || tcpHeader[2] != TcpMagic[2] || tcpHeader[3] != TcpMagic[3])
                throw new InvalidDataException("Gói tin TCP không đúng tiêu đề ZKTeco.");

            int zkLen = BinaryPrimitives.ReadInt32LittleEndian(tcpHeader.AsSpan(4, 4));
            if (zkLen < 8 || zkLen > 4 * 1024 * 1024)
                throw new InvalidDataException($"Độ dài gói tin ZKTeco không hợp lệ ({zkLen}).");

            byte[] zkBuf = await ReadExactAsync(stream, zkLen, ct).ConfigureAwait(false);
            ushort command = BinaryPrimitives.ReadUInt16LittleEndian(zkBuf.AsSpan(0, 2));
            ushort sessionId = BinaryPrimitives.ReadUInt16LittleEndian(zkBuf.AsSpan(4, 2));
            ushort replyId = BinaryPrimitives.ReadUInt16LittleEndian(zkBuf.AsSpan(6, 2));
            byte[] payload = zkLen > 8 ? zkBuf.AsSpan(8).ToArray() : Array.Empty<byte>();
            return (command, sessionId, replyId, payload);
        }

        private static async Task<byte[]> ReadExactAsync(NetworkStream stream, int length, CancellationToken ct)
        {
            byte[] buffer = new byte[length];
            int offset = 0;
            while (offset < length)
            {
                int read = await stream.ReadAsync(buffer, offset, length - offset, ct).ConfigureAwait(false);
                if (read <= 0)
                    throw new EndOfStreamException("Máy chấm công đã đóng kết nối TCP đột ngột.");
                offset += read;
            }
            return buffer;
        }

        /// <summary>Tính mã kiểm tra 16-bit một bù chuẩn giao thức ZKTeco.</summary>
        public static ushort CalculateChecksum(ReadOnlySpan<byte> buf)
        {
            uint sum = 0;
            int i = 0;
            while (i + 1 < buf.Length)
            {
                sum += BinaryPrimitives.ReadUInt16LittleEndian(buf.Slice(i, 2));
                if (sum > 0xFFFF) sum = (sum & 0xFFFF) + (sum >> 16);
                i += 2;
            }
            if (i < buf.Length)
            {
                sum += buf[i];
                if (sum > 0xFFFF) sum = (sum & 0xFFFF) + (sum >> 16);
            }
            return (ushort)(~sum & 0xFFFF);
        }

        /// <summary>Tạo khóa xác thực CommKey 4 byte theo thuật toán đảo bit của ZKTeco.</summary>
        private static byte[] MakeCommKey(int key, ushort sessionId, byte ticks = 50)
        {
            uint k = 0;
            for (int i = 0; i < 32; i++)
            {
                if ((key & (1 << i)) != 0)
                    k = (k << 1) | 1u;
                else
                    k <<= 1;
            }
            k += sessionId;
            byte[] b = new byte[4];
            BinaryPrimitives.WriteUInt32LittleEndian(b, k);
            b[0] ^= (byte)'Z';
            b[1] ^= (byte)'K';
            b[2] ^= (byte)'S';
            b[3] ^= (byte)'O';
            ushort h0 = BinaryPrimitives.ReadUInt16LittleEndian(b.AsSpan(0, 2));
            ushort h1 = BinaryPrimitives.ReadUInt16LittleEndian(b.AsSpan(2, 2));
            BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(0, 2), h1);
            BinaryPrimitives.WriteUInt16LittleEndian(b.AsSpan(2, 2), h0);
            b[0] ^= ticks;
            b[1] ^= ticks;
            b[2] = ticks;
            b[3] ^= ticks;
            return b;
        }

        /// <summary>Giải mã danh sách bản ghi chấm công chuẩn 40 byte (hoặc 16 byte rút gọn) từ ZKTeco.</summary>
        public static List<In_DevicePunchRecord> ParseAttendancePayload(byte[] data)
        {
            var records = new List<In_DevicePunchRecord>();
            if (data.Length < 16) return records;

            int offset = 0;
            // Một số firmware ZKTeco gắn 4 byte đầu là kích thước dữ liệu
            if (data.Length >= 44 && (data.Length - 4) % 40 == 0)
                offset = 4;

            if ((data.Length - offset) % 40 == 0)
            {
                for (int pos = offset; pos + 40 <= data.Length; pos += 40)
                {
                    string userId = Encoding.ASCII.GetString(data, pos + 2, 24).TrimEnd(' ', ' ');
                    byte verifyCode = data[pos + 26];
                    uint packedTime = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(pos + 27, 4));
                    byte stateCode = data[pos + 31];

                    if (string.IsNullOrWhiteSpace(userId)) continue;
                    DateTime? punchTime = DecodeZkTimestamp(packedTime);
                    if (!punchTime.HasValue) continue;

                    records.Add(new En_DevicePunchRecord
                    {
                        DeviceUserId = userId,
                        PunchTime = punchTime.Value,
                        PunchState = MapPunchState(stateCode),
                        VerifyMode = MapVerifyMode(verifyCode)
                    });
                }
            }
            else if ((data.Length - offset) % 16 == 0)
            {
                for (int pos = offset; pos + 16 <= data.Length; pos += 16)
                {
                    ushort uid = BinaryPrimitives.ReadUInt16LittleEndian(data.AsSpan(pos, 2));
                    byte verifyCode = data[pos + 2];
                    uint packedTime = BinaryPrimitives.ReadUInt32LittleEndian(data.AsSpan(pos + 4, 4));
                    byte stateCode = data[pos + 8];
                    DateTime? punchTime = DecodeZkTimestamp(packedTime);
                    if (!punchTime.HasValue) continue;

                    records.Add(new En_DevicePunchRecord
                    {
                        DeviceUserId = uid.ToString(),
                        PunchTime = punchTime.Value,
                        PunchState = MapPunchState(stateCode),
                        VerifyMode = MapVerifyMode(verifyCode)
                    });
                }
            }
            return records;
        }

        public static DateTime? DecodeZkTimestamp(uint t)
        {
            try
            {
                int second = (int)(t % 60); t /= 60;
                int minute = (int)(t % 60); t /= 60;
                int hour = (int)(t % 24); t /= 24;
                int day = (int)(t % 31) + 1; t /= 31;
                int month = (int)(t % 12) + 1; t /= 12;
                int year = (int)t + 2000;
                if (year < 2000 || year > 2100) return null;
                return new DateTime(year, month, day, hour, minute, second);
            }
            catch
            {
                return null;
            }
        }

        private static string MapPunchState(byte code) => code switch
        {
            0 or 3 or 4 => "CheckIn",
            1 or 2 or 5 => "CheckOut",
            _ => "Auto"
        };

        private static string MapVerifyMode(byte code) => code switch
        {
            0 => "Password",
            1 => "Fingerprint",
            4 => "Card",
            15 => "Face",
            _ => "Biometric"
        };
    }
}
