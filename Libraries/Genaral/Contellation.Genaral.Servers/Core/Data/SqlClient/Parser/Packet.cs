using System.Diagnostics;

namespace Core.Data.SqlClient.Parser
{
    internal sealed partial class Packet
    {
        public const int UnknownDataLength = -1;

        private int _dataLength;
        private int _totalLength;
        private byte[] _buffer;

        public Packet()
        {
            _dataLength = UnknownDataLength;
        }

        public int DataLength
        {
            get
            {
                CheckDisposed();
                return _dataLength;
            }
            set
            {
                CheckDisposed();
                _dataLength = value;
            }
        }

        /// <summary>
        /// A byte array containing <see cref="CurrentLength"/> bytes of data
        /// </summary>
        public byte[] Buffer
        {
            get
            {
                CheckDisposed();
                return _buffer;
            }
            set
            {
                CheckDisposed();
                _buffer = value;
            }
        }

        /// <summary>
        /// The total count of bytes currently in the <see cref="Buffer"/> array including the tds header bytes
        /// </summary>
        public int CurrentLength
        {
            get
            {
                CheckDisposed();
                return _totalLength;
            }
            set
            {
                CheckDisposed();
                _totalLength = value;
            }
        }

        /// <summary>
        /// If the packet data has enough bytes available to determine the length amount of data that should be present
        /// in the packet then this property will return the count of data bytes that are expected to be in the packet.<br />
        /// If there are not enough bytes to determine the data byte count then this property will throw an exception.<br />
        /// <br />
        /// Call <see cref="HasDataLength"/> to check if there will be a value before using this property.
        /// </summary>
        public int RequiredLength
        {
            get
            {
                CheckDisposed();
                if (!HasDataLength)
                {
                    throw new InvalidOperationException(StringsHelper.GetString(Strings.SQL_Packet_RequiredLengthUnavailable));
                }
                return TdsEnums.HEADER_LEN + _dataLength;
            }
        }

        /// <summary>
        /// returns a boolean value indicating if there are enough total bytes available in the <see cref="Buffer"/> to read the tds header
        /// </summary>
        public bool HasHeader => _totalLength >= TdsEnums.HEADER_LEN;

        /// <summary>
        /// returns a boolean value indicating if the <see cref="DataLength"/> value has been set.
        /// </summary>
        public bool HasDataLength => _dataLength >= 0;

        /// <summary>
        /// returns a boolean value indicating whether the <see cref="Buffer"/> contains enough
        /// data for a valid tds header, has a <see cref="DataLength"/> set and that the
        /// <see cref="CurrentLength"/> is greater than or equal to the <see cref="DataLength"/> + tds header length.<br />
        /// </summary>
        public bool ContainsCompletePacket => _dataLength != UnknownDataLength && (TdsEnums.HEADER_LEN + _dataLength) <= _totalLength;

        /// <summary>
        /// returns a <seealso href="ReadOnlySpan&lt;byte&gt;"/> containing the first 8 bytes of the <see cref="Buffer"/> array which will
        /// contain the TDS header bytes. This can be passed to static functions on <see cref="Packet"/> to extract information from the
        /// tds packet header.<br />
        /// Call <see cref="HasHeader "/> before using this function.
        /// </summary>
        /// <returns></returns>
        public ReadOnlySpan<byte> GetHeaderSpan() => _buffer.AsSpan(0, TdsEnums.HEADER_LEN);

        [Conditional("DEBUG")]
        internal void CheckDisposed() => CheckDisposedImpl();

        [Conditional("DEBUG")]
        internal void SetCreatedBy(int creator) => SetCreatedByImpl(creator);

        partial void SetCreatedByImpl(int creator);

        partial void CheckDisposedImpl();

        public static void ThrowDisposed()
        {
            throw new ObjectDisposedException(nameof(Packet));
        }

        internal static byte GetStatusFromHeader(ReadOnlySpan<byte> header) => header[1];

        internal static int GetDataLengthFromHeader(ReadOnlySpan<byte> header)
        {
            return (header[TdsEnums.HEADER_LEN_FIELD_OFFSET] << 8 | header[TdsEnums.HEADER_LEN_FIELD_OFFSET + 1]) - TdsEnums.HEADER_LEN;
        }
        internal static int GetSpidFromHeader(ReadOnlySpan<byte> header)
        {
            return (header[TdsEnums.SPID_OFFSET] << 8 | header[TdsEnums.SPID_OFFSET + 1]);
        }
        internal static int GetIDFromHeader(ReadOnlySpan<byte> header)
        {
            return header[TdsEnums.HEADER_LEN_FIELD_OFFSET + 4];
        }

        internal static int GetDataLengthFromHeader(Packet packet) => GetDataLengthFromHeader(packet.GetHeaderSpan());

        internal static bool GetIsEOMFromHeader(ReadOnlySpan<byte> header) => GetStatusFromHeader(header) == 1;
    }

#if DEBUG
    internal sealed partial class Packet
    {
        private int _createdBy;
        private bool _disposed;

        public int CreatedBy => _createdBy;

        [Conditional("DEBUG")]
        public void Dispose()
        {
            _disposed = true;
        }

        partial void SetCreatedByImpl(int creator) => _createdBy = creator;

        partial void CheckDisposedImpl()
        {
            if (_disposed)
            {
                ThrowDisposed();
            }
        }
    }
#endif
}
