// Thêm mới: Bộ phân tích luồng token phản hồi MS-TDS 7.4 (COLMETADATA, ROW, NBCROW, DONE, ERROR, INFO, LOGINACK, ENVCHANGE).
using System.Buffers.Binary;
using System.Data;

namespace Contellation.Genaral.Servers.Tds
{
    /// <summary>
    /// Một bảng kết quả trả về từ câu lệnh SQL.
    /// </summary>
    internal sealed class TdsResultSet
    {
        public List<TdsColumnMeta> Columns { get; } = new();
        public List<object[]> Rows { get; } = new();

        /// <summary>Chuyển đổi bảng kết quả sang <see cref="DataTable"/> chuẩn của .NET.</summary>
        public DataTable ToDataTable()
        {
            var dt = new DataTable();
            var usedNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < Columns.Count; i++)
            {
                string colName = string.IsNullOrEmpty(Columns[i].Name) ? $"Column{i + 1}" : Columns[i].Name;
                string uniqueName = colName;
                int suffix = 1;
                while (!usedNames.Add(uniqueName))
                    uniqueName = $"{colName}{suffix++}";

                dt.Columns.Add(uniqueName, Columns[i].ClrType);
            }

            foreach (object[] row in Rows)
                dt.Rows.Add(row);

            return dt;
        }
    }

    /// <summary>
    /// Kết quả tổng hợp sau khi phân tích trọn vẹn một phản hồi TDS 7.4.
    /// </summary>
    internal sealed class TdsExecutionResult
    {
        public List<TdsResultSet> ResultSets { get; } = new();
        public List<SqlServerError> Errors { get; } = new();
        public List<SqlServerError> InfoMessages { get; } = new();
        public long RowsAffected { get; set; }
        public bool LoginSucceeded { get; set; }

        /// <summary>Thêm mới: Phiên bản TDS mà SQL Server xác nhận trong token LOGINACK (big-endian theo MS-TDS 2.2.7.14).</summary>
        public uint? LoginAckTdsVersion { get; set; }

        /// <summary>Chuỗi tên token theo đúng thứ tự SQL Server gửi, dùng để chẩn đoán đăng nhập.</summary>
        public List<string> TokenTrace { get; } = new();
        public int? NegotiatedPacketSize { get; set; }
        public string? CurrentDatabase { get; set; }
        public bool TransactionDescriptorChanged { get; set; }
        public ulong NewTransactionDescriptor { get; set; }
        public int? ReturnStatus { get; set; }

        /// <summary>Token thử thách SSPI (0xED) nhận từ máy chủ trong quá trình Windows Authentication.</summary>
        public byte[]? SspiChallenge { get; set; }

        /// <summary>Trả về <see cref="DataTable"/> đầu tiên (hoặc bảng rỗng nếu không có dữ liệu).</summary>
        public DataTable ToFirstDataTable() =>
            ResultSets.Count > 0 ? ResultSets[0].ToDataTable() : new DataTable();

        /// <summary>Trả về toàn bộ các bảng kết quả dạng <see cref="DataSet"/>.</summary>
        public DataSet ToDataSet()
        {
            var ds = new DataSet();
            foreach (TdsResultSet rs in ResultSets)
                ds.Tables.Add(rs.ToDataTable());
            return ds;
        }
    }

    /// <summary>
    /// Phân tích toàn bộ mảng byte phản hồi Tabular Result (0x04) thành <see cref="TdsExecutionResult"/>.
    /// </summary>
    internal static class TdsTokenParser
    {
        public static TdsExecutionResult Parse(byte[] payload) => Parse(payload.AsSpan());

        public static TdsExecutionResult Parse(ReadOnlySpan<byte> payload)
        {
            var result = new TdsExecutionResult();
            TdsResultSet? currentSet = null;
            int pos = 0;

            while (pos < payload.Length)
            {
                byte token = payload[pos++];
                // Thêm mới: Ghi lại từng token trong phản hồi để thấy SQL Server đã gửi ERROR hay không.
                result.TokenTrace.Add(token switch
                {
                    TdsProtocol.TokenEnvChange => "ENVCHANGE",
                    TdsProtocol.TokenInfo => "INFO",
                    TdsProtocol.TokenError => "ERROR",
                    TdsProtocol.TokenLoginAck => "LOGINACK",
                    TdsProtocol.TokenSspi => "SSPI",
                    TdsProtocol.TokenDone => "DONE",
                    TdsProtocol.TokenDoneProc => "DONEPROC",
                    TdsProtocol.TokenDoneInProc => "DONEINPROC",
                    TdsProtocol.TokenFeatureExtAck => "FEATUREEXTACK",
                    TdsProtocol.TokenOrder => "ORDER",
                    TdsProtocol.TokenReturnStatus => "RETURNSTATUS",
                    TdsProtocol.TokenReturnValue => "RETURNVALUE",
                    TdsProtocol.TokenColMetaData => "COLMETADATA",
                    TdsProtocol.TokenRow => "ROW",
                    TdsProtocol.TokenNbcRow => "NBCROW",
                    _ => $"0x{token:X2}"
                });

                switch (token)
                {
                    case TdsProtocol.TokenColMetaData:
                    {
                        ushort colCount = BinaryPrimitives.ReadUInt16LittleEndian(payload.Slice(pos, 2));
                        pos += 2;
                        if (colCount == 0xFFFF)
                        {
                            currentSet = null;
                            break;
                        }

                        currentSet = new TdsResultSet();
                        for (int i = 0; i < colCount; i++)
                        {
                            pos += 4; // UserType (4 byte trong TDS 7.2+)
                            pos += 2; // Flags
                            TdsColumnMeta col = TdsTypeSystem.ReadTypeInfo(payload, ref pos);
                            col.Name = TdsTypeSystem.ReadBVarChar(payload, ref pos);
                            currentSet.Columns.Add(col);
                        }
                        result.ResultSets.Add(currentSet);
                        break;
                    }

                    case TdsProtocol.TokenRow:
                    {
                        if (currentSet is null)
                            throw new SqlServerException("Nhận được token ROW nhưng chưa có COLMETADATA.");

                        object[] values = new object[currentSet.Columns.Count];
                        for (int i = 0; i < currentSet.Columns.Count; i++)
                            values[i] = TdsTypeSystem.ReadColumnValue(payload, ref pos, currentSet.Columns[i]);
                        currentSet.Rows.Add(values);
                        break;
                    }

                    case TdsProtocol.TokenNbcRow:
                    {
                        if (currentSet is null)
                            throw new SqlServerException("Nhận được token NBCROW nhưng chưa có COLMETADATA.");

                        int colCount = currentSet.Columns.Count;
                        int bitmapLen = (colCount + 7) / 8;
                        ReadOnlySpan<byte> bitmap = payload.Slice(pos, bitmapLen);
                        pos += bitmapLen;

                        object[] values = new object[colCount];
                        for (int i = 0; i < colCount; i++)
                        {
                            bool isNull = (bitmap[i >> 3] & (1 << (i & 7))) != 0;
                            values[i] = isNull
                                ? DBNull.Value
                                : TdsTypeSystem.ReadColumnValue(payload, ref pos, currentSet.Columns[i]);
                        }
                        currentSet.Rows.Add(values);
                        break;
                    }

                    case TdsProtocol.TokenDone:
                    case TdsProtocol.TokenDoneProc:
                    case TdsProtocol.TokenDoneInProc:
                    {
                        ushort status = BinaryPrimitives.ReadUInt16LittleEndian(payload.Slice(pos, 2));
                        pos += 2;
                        pos += 2; // CurCmd
                        long rowCount = BinaryPrimitives.ReadInt64LittleEndian(payload.Slice(pos, 8));
                        pos += 8;

                        if ((status & TdsProtocol.DoneCount) != 0)
                            result.RowsAffected += rowCount;
                        break;
                    }

                    case TdsProtocol.TokenError:
                    case TdsProtocol.TokenInfo:
                    {
                        ushort tokenLen = BinaryPrimitives.ReadUInt16LittleEndian(payload.Slice(pos, 2));
                        pos += 2;
                        int tokenEnd = pos + tokenLen;

                        int number = BinaryPrimitives.ReadInt32LittleEndian(payload.Slice(pos, 4)); pos += 4;
                        byte state = payload[pos++];
                        byte severity = payload[pos++];
                        string message = TdsTypeSystem.ReadUsVarChar(payload, ref pos);
                        string server = TdsTypeSystem.ReadBVarChar(payload, ref pos);
                        string proc = TdsTypeSystem.ReadBVarChar(payload, ref pos);
                        int line = BinaryPrimitives.ReadInt32LittleEndian(payload.Slice(pos, 4)); pos += 4;

                        var err = new SqlServerError(number, state, severity, message, server, proc, line);
                        if (token == TdsProtocol.TokenError)
                            result.Errors.Add(err);
                        else
                            result.InfoMessages.Add(err);

                        pos = tokenEnd;
                        break;
                    }

                    case TdsProtocol.TokenLoginAck:
                    {
                        ushort tokenLen = BinaryPrimitives.ReadUInt16LittleEndian(payload.Slice(pos, 2));
                        // Thêm mới: Lưu TDSVersion trong LOGINACK để biết máy chủ đã chọn phiên bản TDS nào.
                        if (tokenLen >= 5 && pos + 2 + 5 <= payload.Length)
                            result.LoginAckTdsVersion = BinaryPrimitives.ReadUInt32BigEndian(payload.Slice(pos + 3, 4));
                        pos += 2 + tokenLen;
                        result.LoginSucceeded = true;
                        break;
                    }

                    case TdsProtocol.TokenEnvChange:
                    {
                        ushort tokenLen = BinaryPrimitives.ReadUInt16LittleEndian(payload.Slice(pos, 2));
                        pos += 2;
                        int tokenEnd = pos + tokenLen;

                        byte envType = payload[pos++];
                        switch (envType)
                        {
                            case TdsProtocol.EnvDatabase:
                                result.CurrentDatabase = TdsTypeSystem.ReadBVarChar(payload, ref pos);
                                break;

                            case TdsProtocol.EnvPacketSize:
                            {
                                string newSizeStr = TdsTypeSystem.ReadBVarChar(payload, ref pos);
                                if (int.TryParse(newSizeStr, out int parsedSize))
                                    result.NegotiatedPacketSize = parsedSize;
                                break;
                            }

                            case TdsProtocol.EnvBeginTransaction:
                            {
                                byte newLen = payload[pos++];
                                if (newLen == 8)
                                {
                                    result.TransactionDescriptorChanged = true;
                                    result.NewTransactionDescriptor = BinaryPrimitives.ReadUInt64LittleEndian(payload.Slice(pos, 8));
                                }
                                break;
                            }

                            case TdsProtocol.EnvCommitTransaction:
                            case TdsProtocol.EnvRollbackTransaction:
                                result.TransactionDescriptorChanged = true;
                                result.NewTransactionDescriptor = 0;
                                break;
                        }

                        pos = tokenEnd;
                        break;
                    }

                    // Thêm mới: Giải mã token SSPI (0xED) cho luồng bắt tay Windows Authentication.
                    case TdsProtocol.TokenSspi:
                    {
                        ushort tokenLen = BinaryPrimitives.ReadUInt16LittleEndian(payload.Slice(pos, 2));
                        pos += 2;
                        result.SspiChallenge = payload.Slice(pos, tokenLen).ToArray();
                        pos += tokenLen;
                        break;
                    }

                    case TdsProtocol.TokenReturnStatus:
                    {
                        result.ReturnStatus = BinaryPrimitives.ReadInt32LittleEndian(payload.Slice(pos, 4));
                        pos += 4;
                        break;
                    }

                    case TdsProtocol.TokenOrder:
                    {
                        ushort len = BinaryPrimitives.ReadUInt16LittleEndian(payload.Slice(pos, 2));
                        pos += 2 + len;
                        break;
                    }

                    case TdsProtocol.TokenFeatureExtAck:
                    {
                        while (pos < payload.Length)
                        {
                            byte featureId = payload[pos++];
                            if (featureId == 0xFF) break;
                            int dataLen = BinaryPrimitives.ReadInt32LittleEndian(payload.Slice(pos, 4));
                            pos += 4 + dataLen;
                        }
                        break;
                    }

                    case TdsProtocol.TokenReturnValue:
                    {
                        pos += 2; // ParamOrdinal
                        TdsTypeSystem.ReadBVarChar(payload, ref pos); // ParamName
                        pos += 1; // Status
                        pos += 4; // UserType
                        pos += 2; // Flags
                        TdsColumnMeta col = TdsTypeSystem.ReadTypeInfo(payload, ref pos);
                        _ = TdsTypeSystem.ReadColumnValue(payload, ref pos, col);
                        break;
                    }

                    default:
                        throw new SqlServerException($"Nhận được token TDS không xác định: 0x{token:X2} tại vị trí {pos - 1}.");
                }
            }

            return result;
        }
    }
}
