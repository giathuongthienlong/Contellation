// Thêm mới: Bộ đọc/ghi gói tin TDS có xử lý đọc từng phần (partial read), chia gói theo PacketSize,
// giới hạn dung lượng phản hồi chống OOM và gửi gói Attention (0x06) khi hủy lệnh.
using System.Buffers.Binary;

namespace Contellation.Genaral.Servers.Tds
{
    /// <summary>
    /// Quản lý đóng khung đọc/ghi gói tin TDS 7.4 trên một <see cref="Stream"/> (NetworkStream hoặc SslStream).
    /// </summary>
    internal sealed class TdsPacketIO
    {
        private Stream _stream;
        private int _packetSize;
        private readonly int _maxResponseBytes;

        public TdsPacketIO(Stream stream, int packetSize, int maxResponseBytes)
        {
            _stream = stream;
            _packetSize = packetSize;
            _maxResponseBytes = maxResponseBytes;
        }

        public Stream Stream => _stream;

        /// <summary>Chuyển đổi luồng dữ liệu nền (ví dụ từ NetworkStream sang SslStream sau khi bắt tay TLS).</summary>
        public void SetStream(Stream stream) => _stream = stream;

        /// <summary>Cập nhật kích thước gói TDS sau khi SQL Server thương lượng qua ENVCHANGE.</summary>
        public void SetPacketSize(int packetSize)
        {
            if (packetSize is >= SqlServerOptions.MinPacketSize and <= SqlServerOptions.MaxPacketSize)
                _packetSize = packetSize;
        }

        /// <summary>
        /// Gửi một thông điệp TDS (tự động cắt thành nhiều gói theo <c>_packetSize</c> và đặt cờ EOM ở gói cuối).
        /// </summary>
        public async Task WriteMessageAsync(byte packetType, ReadOnlyMemory<byte> payload, bool resetConnection, CancellationToken ct)
        {
            int maxPayload = Math.Max(TdsProtocol.HeaderLength, _packetSize - TdsProtocol.HeaderLength);
            int total = payload.Length;
            int offset = 0;
            // Thay đổi: Đặt lại packetId = 1 cho mỗi thông điệp TDS mới theo chuẩn MS-TDS 2.2.3.1.5.
            byte packetId = 1;
            bool first = true;

            do
            {
                int chunk = Math.Min(maxPayload, total - offset);
                bool isLast = offset + chunk >= total;

                byte status = isLast ? TdsProtocol.StatusEom : TdsProtocol.StatusNormal;
                if (first && resetConnection)
                    status |= TdsProtocol.StatusResetConnection;

                byte[] packet = new byte[TdsProtocol.HeaderLength + chunk];
                packet[0] = packetType;
                packet[1] = status;
                BinaryPrimitives.WriteUInt16BigEndian(packet.AsSpan(2, 2), (ushort)packet.Length);
                packet[6] = packetId++;

                if (chunk > 0)
                    payload.Slice(offset, chunk).CopyTo(packet.AsMemory(TdsProtocol.HeaderLength, chunk));

                await _stream.WriteAsync(packet, ct).ConfigureAwait(false);
                offset += chunk;
                first = false;
            }
            while (offset < total);

            await _stream.FlushAsync(ct).ConfigureAwait(false);
        }

        /// <summary>
        /// Đọc trọn vẹn một thông điệp phản hồi TDS (ghép nhiều gói cho tới cờ EOM) với giới hạn dung lượng chống OOM.
        /// </summary>
        public async Task<byte[]> ReadMessageAsync(CancellationToken ct)
        {
            using var ms = new MemoryStream();
            byte[] header = new byte[TdsProtocol.HeaderLength];

            while (true)
            {
                await ReadExactAsync(header, ct).ConfigureAwait(false);

                byte status = header[1];
                int packetLength = BinaryPrimitives.ReadUInt16BigEndian(header.AsSpan(2, 2));
                if (packetLength < TdsProtocol.HeaderLength)
                    throw new SqlServerException($"Gói TDS phản hồi có độ dài không hợp lệ ({packetLength} byte).");

                int payloadLength = packetLength - TdsProtocol.HeaderLength;
                if (ms.Length + payloadLength > _maxResponseBytes)
                {
                    throw new SqlServerException(
                        $"Dung lượng phản hồi từ SQL Server vượt quá giới hạn an toàn ({_maxResponseBytes:N0} byte). " +
                        "Hãy thu hẹp truy vấn (TOP/phân trang) hoặc tăng MaxResponseBytes nếu thực sự cần.");
                }

                if (payloadLength > 0)
                {
                    byte[] chunk = new byte[payloadLength];
                    await ReadExactAsync(chunk, ct).ConfigureAwait(false);
                    ms.Write(chunk, 0, payloadLength);
                }

                if ((status & TdsProtocol.StatusEom) != 0)
                    break;
            }

            return ms.ToArray();
        }

        /// <summary>
        /// Gửi gói Attention (0x06) để yêu cầu SQL Server hủy lệnh đang chạy khi hết timeout hoặc bị hủy qua CancellationToken.
        /// </summary>
        public async Task SendAttentionAsync()
        {
            byte[] packet = new byte[TdsProtocol.HeaderLength];
            packet[0] = TdsProtocol.PacketAttention;
            packet[1] = TdsProtocol.StatusEom;
            BinaryPrimitives.WriteUInt16BigEndian(packet.AsSpan(2, 2), TdsProtocol.HeaderLength);
            packet[6] = 1;

            using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            await _stream.WriteAsync(packet, cts.Token).ConfigureAwait(false);
            await _stream.FlushAsync(cts.Token).ConfigureAwait(false);
        }

        private async Task ReadExactAsync(byte[] buffer, CancellationToken ct)
        {
            int total = 0;
            while (total < buffer.Length)
            {
                int read = await _stream.ReadAsync(buffer.AsMemory(total, buffer.Length - total), ct).ConfigureAwait(false);
                if (read == 0)
                    throw new IOException("Kết nối tới SQL Server đã bị đóng bất ngờ khi đang đọc dữ liệu.");
                total += read;
            }
        }
    }
}
