// Thêm mới: Hệ thống giải mã kiểu dữ liệu MS-TDS 7.4 (Server -> .NET) và mã hóa tham số RPC sp_executesql (.NET -> Server).
// Hỗ trợ đầy đủ các kiểu dữ liệu SQL Server phổ biến kể cả PLP (NVARCHAR(MAX), VARBINARY(MAX), XML) và NBCROW.
using System.Buffers.Binary;
using System.Globalization;
using System.Text;

namespace Contellation.Genaral.Servers.Tds
{
    /// <summary>
    /// Thông tin siêu dữ liệu của một cột nhận được từ token COLMETADATA (0x81).
    /// </summary>
    internal sealed class TdsColumnMeta
    {
        public string Name { get; set; } = string.Empty;
        public byte TypeId { get; set; }
        public int MaxLength { get; set; }
        public byte Precision { get; set; }
        public byte Scale { get; set; }
        public bool IsPlp { get; set; }
        public Type ClrType { get; set; } = typeof(object);
    }

    /// <summary>
    /// Bộ đọc/ghi kiểu dữ liệu nhị phân theo chuẩn MS-TDS 7.4.
    /// </summary>
    internal static class TdsTypeSystem
    {
        // Collation mặc định: SQL_Latin1_General_CP1_CI_AS
        private static readonly byte[] _defaultCollation = { 0x09, 0x04, 0xD0, 0x00, 0x34 };
        private static readonly DateTime _sqlDateEpoch = new(1900, 1, 1, 0, 0, 0, DateTimeKind.Unspecified);

        // Mã kiểu dữ liệu TDS (TYPE_INFO)
        public const byte TypeNull = 0x1F;
        public const byte TypeInt1 = 0x30;
        public const byte TypeBit = 0x32;
        public const byte TypeInt2 = 0x34;
        public const byte TypeInt4 = 0x38;
        public const byte TypeSmallDateTime = 0x3A;
        public const byte TypeFloat4 = 0x3B;
        public const byte TypeMoney = 0x3C;
        public const byte TypeDateTime = 0x3D;
        public const byte TypeFloat8 = 0x3E;
        public const byte TypeSmallMoney = 0x7A;
        public const byte TypeInt8 = 0x7F;

        public const byte TypeGuid = 0x24;
        public const byte TypeIntN = 0x26;
        public const byte TypeDate = 0x28;
        public const byte TypeTime = 0x29;
        public const byte TypeDateTime2 = 0x2A;
        public const byte TypeDateTimeOffset = 0x2B;
        public const byte TypeBitN = 0x68;
        public const byte TypeDecimalN = 0x6A;
        public const byte TypeNumericN = 0x6C;
        public const byte TypeFloatN = 0x6D;
        public const byte TypeMoneyN = 0x6E;
        public const byte TypeDateTimeN = 0x6F;

        public const byte TypeBigVarBinary = 0xA5;
        public const byte TypeBigVarChar = 0xA7;
        public const byte TypeBigBinary = 0xAD;
        public const byte TypeBigChar = 0xAF;
        public const byte TypeNVarChar = 0xE7;
        public const byte TypeNChar = 0xEF;
        public const byte TypeXml = 0xF1;
        public const byte TypeText = 0x23;
        public const byte TypeNText = 0x63;
        public const byte TypeImage = 0x22;
        public const byte TypeVariant = 0x62;

        /// <summary>
        /// Đọc khối TYPE_INFO trong token COLMETADATA cho một cột.
        /// </summary>
        public static TdsColumnMeta ReadTypeInfo(ReadOnlySpan<byte> data, ref int pos)
        {
            byte typeId = ReadByte(data, ref pos);
            var col = new TdsColumnMeta { TypeId = typeId };

            switch (typeId)
            {
                case TypeNull:
                    col.ClrType = typeof(object);
                    break;
                case TypeBit:
                    col.MaxLength = 1; col.ClrType = typeof(bool);
                    break;
                case TypeInt1:
                    col.MaxLength = 1; col.ClrType = typeof(byte);
                    break;
                case TypeInt2:
                    col.MaxLength = 2; col.ClrType = typeof(short);
                    break;
                case TypeInt4:
                    col.MaxLength = 4; col.ClrType = typeof(int);
                    break;
                case TypeInt8:
                    col.MaxLength = 8; col.ClrType = typeof(long);
                    break;
                case TypeFloat4:
                    col.MaxLength = 4; col.ClrType = typeof(float);
                    break;
                case TypeFloat8:
                    col.MaxLength = 8; col.ClrType = typeof(double);
                    break;
                case TypeSmallMoney:
                    col.MaxLength = 4; col.ClrType = typeof(decimal);
                    break;
                case TypeMoney:
                    col.MaxLength = 8; col.ClrType = typeof(decimal);
                    break;
                case TypeSmallDateTime:
                    col.MaxLength = 4; col.ClrType = typeof(DateTime);
                    break;
                case TypeDateTime:
                    col.MaxLength = 8; col.ClrType = typeof(DateTime);
                    break;
                case TypeDate:
                    col.MaxLength = 3; col.ClrType = typeof(DateTime);
                    break;

                case TypeTime:
                    col.Scale = ReadByte(data, ref pos);
                    col.ClrType = typeof(TimeSpan);
                    break;
                case TypeDateTime2:
                    col.Scale = ReadByte(data, ref pos);
                    col.ClrType = typeof(DateTime);
                    break;
                case TypeDateTimeOffset:
                    col.Scale = ReadByte(data, ref pos);
                    col.ClrType = typeof(DateTimeOffset);
                    break;

                case TypeGuid:
                    col.MaxLength = ReadByte(data, ref pos);
                    col.ClrType = typeof(Guid);
                    break;
                case TypeBitN:
                    col.MaxLength = ReadByte(data, ref pos);
                    col.ClrType = typeof(bool);
                    break;
                case TypeIntN:
                    col.MaxLength = ReadByte(data, ref pos);
                    col.ClrType = col.MaxLength switch
                    {
                        1 => typeof(byte),
                        2 => typeof(short),
                        4 => typeof(int),
                        _ => typeof(long)
                    };
                    break;
                case TypeFloatN:
                    col.MaxLength = ReadByte(data, ref pos);
                    col.ClrType = col.MaxLength == 4 ? typeof(float) : typeof(double);
                    break;
                case TypeMoneyN:
                    col.MaxLength = ReadByte(data, ref pos);
                    col.ClrType = typeof(decimal);
                    break;
                case TypeDateTimeN:
                    col.MaxLength = ReadByte(data, ref pos);
                    col.ClrType = typeof(DateTime);
                    break;

                case TypeDecimalN:
                case TypeNumericN:
                    col.MaxLength = ReadByte(data, ref pos);
                    col.Precision = ReadByte(data, ref pos);
                    col.Scale = ReadByte(data, ref pos);
                    col.ClrType = typeof(decimal);
                    break;

                case TypeBigVarBinary:
                case TypeBigBinary:
                    col.MaxLength = ReadUInt16(data, ref pos);
                    col.IsPlp = col.MaxLength == 0xFFFF;
                    col.ClrType = typeof(byte[]);
                    break;

                case TypeBigVarChar:
                case TypeBigChar:
                case TypeNVarChar:
                case TypeNChar:
                    col.MaxLength = ReadUInt16(data, ref pos);
                    col.IsPlp = col.MaxLength == 0xFFFF;
                    pos += 5; // Bỏ qua 5 byte collation
                    col.ClrType = typeof(string);
                    break;

                case TypeXml:
                    byte schemaPresent = ReadByte(data, ref pos);
                    if (schemaPresent != 0)
                    {
                        SkipBVarChar(data, ref pos); // dbName
                        SkipBVarChar(data, ref pos); // owningSchema
                        SkipUsVarChar(data, ref pos); // xmlSchemaCollection
                    }
                    col.IsPlp = true;
                    col.ClrType = typeof(string);
                    break;

                case TypeText:
                case TypeNText:
                case TypeImage:
                    col.MaxLength = ReadInt32(data, ref pos);
                    if (typeId != TypeImage) pos += 5; // collation
                    int numParts = ReadByte(data, ref pos);
                    for (int p = 0; p < numParts; p++) SkipUsVarChar(data, ref pos);
                    col.ClrType = typeId == TypeImage ? typeof(byte[]) : typeof(string);
                    break;

                case TypeVariant:
                    col.MaxLength = ReadInt32(data, ref pos);
                    col.ClrType = typeof(object);
                    break;

                default:
                    throw new SqlServerException($"Kiểu dữ liệu TDS 0x{typeId:X2} chưa được hỗ trợ trong trình giải mã.");
            }

            return col;
        }

        /// <summary>
        /// Đọc giá trị của một cột trong token ROW (0xD1) hoặc NBCROW (0xD2).
        /// </summary>
        public static object ReadColumnValue(ReadOnlySpan<byte> data, ref int pos, TdsColumnMeta col)
        {
            switch (col.TypeId)
            {
                case TypeNull:
                    return DBNull.Value;
                case TypeBit:
                    return ReadByte(data, ref pos) != 0;
                case TypeInt1:
                    return ReadByte(data, ref pos);
                case TypeInt2:
                    return ReadInt16(data, ref pos);
                case TypeInt4:
                    return ReadInt32(data, ref pos);
                case TypeInt8:
                    return ReadInt64(data, ref pos);
                case TypeFloat4:
                    return BitConverter.Int32BitsToSingle(ReadInt32(data, ref pos));
                case TypeFloat8:
                    return BitConverter.Int64BitsToDouble(ReadInt64(data, ref pos));
                case TypeSmallMoney:
                    return ReadInt32(data, ref pos) / 10000m;
                case TypeMoney:
                    return ReadMoney8(data, ref pos);
                case TypeSmallDateTime:
                    return ReadSmallDateTime(data, ref pos);
                case TypeDateTime:
                    return ReadDateTime8(data, ref pos);

                case TypeBitN:
                {
                    byte len = ReadByte(data, ref pos);
                    return len == 0 ? DBNull.Value : ReadByte(data, ref pos) != 0;
                }
                case TypeIntN:
                {
                    byte len = ReadByte(data, ref pos);
                    return len switch
                    {
                        0 => DBNull.Value,
                        1 => ReadByte(data, ref pos),
                        2 => ReadInt16(data, ref pos),
                        4 => ReadInt32(data, ref pos),
                        8 => ReadInt64(data, ref pos),
                        _ => throw new SqlServerException($"Độ dài INTN không hợp lệ: {len}.")
                    };
                }
                case TypeFloatN:
                {
                    byte len = ReadByte(data, ref pos);
                    return len switch
                    {
                        0 => DBNull.Value,
                        4 => BitConverter.Int32BitsToSingle(ReadInt32(data, ref pos)),
                        8 => BitConverter.Int64BitsToDouble(ReadInt64(data, ref pos)),
                        _ => throw new SqlServerException($"Độ dài FLTN không hợp lệ: {len}.")
                    };
                }
                case TypeMoneyN:
                {
                    byte len = ReadByte(data, ref pos);
                    return len switch
                    {
                        0 => DBNull.Value,
                        4 => ReadInt32(data, ref pos) / 10000m,
                        8 => ReadMoney8(data, ref pos),
                        _ => throw new SqlServerException($"Độ dài MONEYN không hợp lệ: {len}.")
                    };
                }
                case TypeDateTimeN:
                {
                    byte len = ReadByte(data, ref pos);
                    return len switch
                    {
                        0 => DBNull.Value,
                        4 => ReadSmallDateTime(data, ref pos),
                        8 => ReadDateTime8(data, ref pos),
                        _ => throw new SqlServerException($"Độ dài DATETIMN không hợp lệ: {len}.")
                    };
                }
                case TypeGuid:
                {
                    byte len = ReadByte(data, ref pos);
                    if (len == 0) return DBNull.Value;
                    var guid = new Guid(data.Slice(pos, 16));
                    pos += 16;
                    return guid;
                }
                case TypeDecimalN:
                case TypeNumericN:
                {
                    byte len = ReadByte(data, ref pos);
                    if (len == 0) return DBNull.Value;
                    return ReadDecimal(data, ref pos, len, col.Scale);
                }
                case TypeDate:
                {
                    byte len = ReadByte(data, ref pos);
                    if (len == 0) return DBNull.Value;
                    int days = data[pos] | (data[pos + 1] << 8) | (data[pos + 2] << 16);
                    pos += 3;
                    return DateTime.MinValue.AddDays(days);
                }
                case TypeTime:
                {
                    byte len = ReadByte(data, ref pos);
                    if (len == 0) return DBNull.Value;
                    return ReadTimeSpan(data, ref pos, len, col.Scale);
                }
                case TypeDateTime2:
                {
                    byte len = ReadByte(data, ref pos);
                    if (len == 0) return DBNull.Value;
                    int timeLen = len - 3;
                    TimeSpan time = ReadTimeSpan(data, ref pos, timeLen, col.Scale);
                    int days = data[pos] | (data[pos + 1] << 8) | (data[pos + 2] << 16);
                    pos += 3;
                    return DateTime.MinValue.AddDays(days).Add(time);
                }
                case TypeDateTimeOffset:
                {
                    byte len = ReadByte(data, ref pos);
                    if (len == 0) return DBNull.Value;
                    int timeLen = len - 5;
                    TimeSpan time = ReadTimeSpan(data, ref pos, timeLen, col.Scale);
                    int days = data[pos] | (data[pos + 1] << 8) | (data[pos + 2] << 16);
                    pos += 3;
                    short offsetMinutes = ReadInt16(data, ref pos);
                    DateTime utcDt = DateTime.MinValue.AddDays(days).Add(time);
                    var offset = TimeSpan.FromMinutes(offsetMinutes);
                    return new DateTimeOffset(utcDt.Add(offset), offset);
                }
                case TypeBigVarBinary:
                case TypeBigBinary:
                {
                    if (col.IsPlp)
                        return ReadPlpBytes(data, ref pos) ?? (object)DBNull.Value;
                    ushort len = ReadUInt16(data, ref pos);
                    if (len == 0xFFFF) return DBNull.Value;
                    byte[] bytes = data.Slice(pos, len).ToArray();
                    pos += len;
                    return bytes;
                }
                case TypeNVarChar:
                case TypeNChar:
                {
                    if (col.IsPlp)
                    {
                        byte[]? raw = ReadPlpBytes(data, ref pos);
                        return raw is null ? DBNull.Value : Encoding.Unicode.GetString(raw);
                    }
                    ushort len = ReadUInt16(data, ref pos);
                    if (len == 0xFFFF) return DBNull.Value;
                    string s = Encoding.Unicode.GetString(data.Slice(pos, len));
                    pos += len;
                    return s;
                }
                case TypeBigVarChar:
                case TypeBigChar:
                {
                    if (col.IsPlp)
                    {
                        byte[]? raw = ReadPlpBytes(data, ref pos);
                        return raw is null ? DBNull.Value : Encoding.UTF8.GetString(raw);
                    }
                    ushort len = ReadUInt16(data, ref pos);
                    if (len == 0xFFFF) return DBNull.Value;
                    string s = Encoding.UTF8.GetString(data.Slice(pos, len));
                    pos += len;
                    return s;
                }
                case TypeXml:
                {
                    byte[]? raw = ReadPlpBytes(data, ref pos);
                    return raw is null ? DBNull.Value : Encoding.Unicode.GetString(raw);
                }
                case TypeText:
                case TypeNText:
                case TypeImage:
                {
                    byte textPtrLen = ReadByte(data, ref pos);
                    if (textPtrLen == 0) return DBNull.Value;
                    pos += textPtrLen + 8; // bỏ qua textptr + 8 byte timestamp
                    int len = ReadInt32(data, ref pos);
                    if (len < 0) return DBNull.Value;
                    ReadOnlySpan<byte> slice = data.Slice(pos, len);
                    pos += len;
                    return col.TypeId switch
                    {
                        TypeImage => slice.ToArray(),
                        TypeNText => Encoding.Unicode.GetString(slice),
                        _ => Encoding.UTF8.GetString(slice)
                    };
                }
                default:
                    throw new SqlServerException($"Không thể giải mã giá trị cột kiểu TDS 0x{col.TypeId:X2}.");
            }
        }

        /// <summary>
        /// Dựng payload RPC Request (0x03) gọi <c>sp_executesql</c> kèm danh sách tham số có kiểu (chống SQL Injection).
        /// </summary>
        public static byte[] BuildRpcExecuteSqlPayload(string sql, IReadOnlyList<SqlServerParameter> parameters, ulong transactionDescriptor)
        {
            using var ms = new MemoryStream();
            TdsProtocol.WriteAllHeaders(ms, transactionDescriptor);

            // ProcName = 0xFFFF (well-known ProcID), ProcID = 0x000A (sp_executesql), OptionFlags = 0x0000
            WriteUInt16(ms, 0xFFFF);
            WriteUInt16(ms, TdsProtocol.ProcIdSpExecuteSql);
            WriteUInt16(ms, 0x0000);

            // Tham số 1 (positional): @stmt
            WriteNVarCharRpcParam(ms, null, sql);

            if (parameters.Count > 0)
            {
                // Xây dựng chuỗi khai báo @params, ví dụ: "@p0 int,@p1 nvarchar(max)"
                var declParts = new List<string>(parameters.Count);
                foreach (SqlServerParameter p in parameters)
                    declParts.Add($"{p.Name} {GetSqlParamDeclaration(p)}");

                // Tham số 2 (positional): @params
                WriteNVarCharRpcParam(ms, null, string.Join(",", declParts));

                // Tham số 3..N: từng tham số định danh có kiểu
                foreach (SqlServerParameter p in parameters)
                    WriteTypedRpcParam(ms, p);
            }

            return ms.ToArray();
        }

        private static string GetSqlParamDeclaration(SqlServerParameter p)
        {
            // Sửa: Chuẩn hóa thêm các kiểu CLR và suy ra kiểu SQL của NULL từ kiểu khai báo.
            object? val = NormalizeParameterValue(p.Value);
            if (val is null)
            {
                Type? type = NormalizeParameterType(p.DeclaredType);
                if (type == typeof(byte[]))
                    return IsMaxBinary(p.Size) ? "varbinary(max)" : $"varbinary({GetBinaryLength(p.Size, 8000)})";
                if (type == typeof(bool)) return "bit";
                if (type == typeof(byte)) return "tinyint";
                if (type == typeof(short)) return "smallint";
                if (type == typeof(int)) return "int";
                if (type == typeof(long)) return "bigint";
                if (type == typeof(float)) return "real";
                if (type == typeof(double)) return "float";
                if (type == typeof(decimal)) return "decimal(38,10)";
                if (type == typeof(Guid)) return "uniqueidentifier";
                if (type == typeof(DateTime)) return "datetime2(7)";
                if (type == typeof(DateTimeOffset)) return "datetimeoffset(7)";
                if (type == typeof(TimeSpan)) return "time(7)";
                if (type == typeof(DateOnly)) return "date";
                if (p.Size == -1 || p.Size > 4000) return "nvarchar(max)";
                return p.Size > 0 ? $"nvarchar({p.Size.Value})" : "nvarchar(4000)";
            }

            return val switch
            {
                bool => "bit",
                byte => "tinyint",
                short => "smallint",
                int => "int",
                long => "bigint",
                float => "real",
                double => "float",
                decimal => "decimal(38,10)",
                Guid => "uniqueidentifier",
                DateTime => "datetime2(7)",
                DateOnly => "date",
                DateTimeOffset => "datetimeoffset(7)",
                TimeSpan => "time(7)",
                byte[] b => IsMaxBinary(p.Size) || b.Length > 8000 ? "varbinary(max)" : $"varbinary({GetBinaryLength(p.Size, b.Length)})",
                string s => p.Size == -1 || GetStringLength(p.Size, s.Length) > 4000 ? "nvarchar(max)" : $"nvarchar({GetStringLength(p.Size, s.Length)})",
                _ => "nvarchar(max)"
            };
        }

        private static void WriteTypedRpcParam(MemoryStream ms, SqlServerParameter p)
        {
            // Sửa: Dùng cùng bước chuẩn hóa với khai báo tham số và ghi NULL đúng kiểu.
            object? val = NormalizeParameterValue(p.Value);

            if (val is null)
            {
                WriteTypedNullRpcParam(ms, p);
                return;
            }

            switch (val)
            {
                case bool b:
                    WriteRpcParamHeader(ms, p.Name);
                    ms.WriteByte(TypeBitN);
                    ms.WriteByte(1);
                    ms.WriteByte(1);
                    ms.WriteByte(b ? (byte)1 : (byte)0);
                    break;

                case byte u8:
                    WriteRpcParamHeader(ms, p.Name);
                    ms.WriteByte(TypeIntN);
                    ms.WriteByte(1);
                    ms.WriteByte(1);
                    ms.WriteByte(u8);
                    break;

                case short i16:
                    WriteRpcParamHeader(ms, p.Name);
                    ms.WriteByte(TypeIntN);
                    ms.WriteByte(2);
                    ms.WriteByte(2);
                    WriteInt16(ms, i16);
                    break;

                case int i32:
                    WriteRpcParamHeader(ms, p.Name);
                    ms.WriteByte(TypeIntN);
                    ms.WriteByte(4);
                    ms.WriteByte(4);
                    WriteInt32(ms, i32);
                    break;

                case long i64:
                    WriteRpcParamHeader(ms, p.Name);
                    ms.WriteByte(TypeIntN);
                    ms.WriteByte(8);
                    ms.WriteByte(8);
                    WriteInt64(ms, i64);
                    break;

                case float f32:
                    WriteRpcParamHeader(ms, p.Name);
                    ms.WriteByte(TypeFloatN);
                    ms.WriteByte(4);
                    ms.WriteByte(4);
                    WriteInt32(ms, BitConverter.SingleToInt32Bits(f32));
                    break;

                case double f64:
                    WriteRpcParamHeader(ms, p.Name);
                    ms.WriteByte(TypeFloatN);
                    ms.WriteByte(8);
                    ms.WriteByte(8);
                    WriteInt64(ms, BitConverter.DoubleToInt64Bits(f64));
                    break;

                case decimal dec:
                    WriteDecimalRpcParam(ms, p.Name, dec);
                    break;

                case Guid guid:
                    WriteRpcParamHeader(ms, p.Name);
                    ms.WriteByte(TypeGuid);
                    ms.WriteByte(16);
                    ms.WriteByte(16);
                    ms.Write(guid.ToByteArray());
                    break;

                case DateTime dt:
                    WriteDateTime2RpcParam(ms, p.Name, dt);
                    break;

                // Thêm mới: Gửi DateOnly dưới dạng DATE của SQL Server.
                case DateOnly date:
                    WriteRpcParamHeader(ms, p.Name);
                    ms.WriteByte(TypeDate);
                    ms.WriteByte(3);
                    int dayNumber = date.DayNumber;
                    ms.WriteByte((byte)(dayNumber & 0xFF));
                    ms.WriteByte((byte)((dayNumber >> 8) & 0xFF));
                    ms.WriteByte((byte)((dayNumber >> 16) & 0xFF));
                    break;

                case DateTimeOffset dto:
                    WriteDateTimeOffsetRpcParam(ms, p.Name, dto);
                    break;

                case TimeSpan ts:
                    WriteTimeRpcParam(ms, p.Name, ts);
                    break;

                case byte[] bytes:
                    // Sửa: Truyền kích thước để dữ liệu TDS khớp với khai báo varbinary.
                    WriteVarBinaryRpcParam(ms, p.Name, bytes, p.Size);
                    break;

                case string str:
                    // Sửa: Đồng bộ kích thước tùy chọn với khai báo nvarchar.
                    WriteNVarCharRpcParam(ms, p.Name, str, p.Size);
                    break;

                default:
                    WriteNVarCharRpcParam(ms, p.Name, Convert.ToString(val, CultureInfo.InvariantCulture) ?? string.Empty);
                    break;
            }
        }


        // Thêm mới: Chuẩn hóa các kiểu CLR tương đương để khai báo SQL và dữ liệu TDS luôn dùng cùng một kiểu.
        private static object? NormalizeParameterValue(object? val)
        {
            switch (val)
            {
                case null:
                case DBNull:
                    return null;
                case Enum e:
                    Type underlying = Enum.GetUnderlyingType(e.GetType());
                    if (underlying == typeof(long) || underlying == typeof(ulong))
                    {
                        return underlying == typeof(ulong)
                            ? (object)(decimal)Convert.ToUInt64(e, CultureInfo.InvariantCulture)
                            : Convert.ToInt64(e, CultureInfo.InvariantCulture);
                    }
                    return Convert.ToInt32(e, CultureInfo.InvariantCulture);
                case ReadOnlyMemory<byte> readOnlyMemory:
                    return readOnlyMemory.ToArray();
                case Memory<byte> memory:
                    return memory.ToArray();
                case ArraySegment<byte> segment:
                    return segment.Array is null ? Array.Empty<byte>() : segment.ToArray();
                case sbyte i8:
                    return (short)i8;
                case ushort u16:
                    return (int)u16;
                case uint u32:
                    return (long)u32;
                case ulong u64:
                    return (decimal)u64;
                case char ch:
                    return ch.ToString();
                case TimeOnly time:
                    return time.ToTimeSpan();
                case System.Text.Json.JsonElement json:
                    return json.ValueKind switch
                    {
                        System.Text.Json.JsonValueKind.Null or System.Text.Json.JsonValueKind.Undefined => null,
                        System.Text.Json.JsonValueKind.String => json.GetString(),
                        System.Text.Json.JsonValueKind.True => true,
                        System.Text.Json.JsonValueKind.False => false,
                        System.Text.Json.JsonValueKind.Number => json.TryGetInt32(out int number) ? (object)number
                            : json.TryGetInt64(out long longNumber) ? (object)longNumber
                            : json.TryGetDecimal(out decimal decimalNumber) ? (object)decimalNumber
                            : json.GetDouble(),
                        _ => json.GetRawText()
                    };
                default:
                    return val;
            }
        }

        // Thêm mới: Đổi kiểu khai báo sang kiểu CLR đã chuẩn hóa để xác định kiểu SQL của giá trị NULL.
        private static Type? NormalizeParameterType(Type? type)
        {
            if (type is null) return null;
            type = Nullable.GetUnderlyingType(type) ?? type;
            if (type.IsEnum)
            {
                Type underlying = Enum.GetUnderlyingType(type);
                if (underlying == typeof(long)) return typeof(long);
                if (underlying == typeof(ulong)) return typeof(decimal);
                return typeof(int);
            }
            if (type == typeof(ReadOnlyMemory<byte>) || type == typeof(Memory<byte>) || type == typeof(ArraySegment<byte>))
                return typeof(byte[]);
            if (type == typeof(sbyte)) return typeof(short);
            if (type == typeof(ushort)) return typeof(int);
            if (type == typeof(uint)) return typeof(long);
            if (type == typeof(ulong)) return typeof(decimal);
            if (type == typeof(char)) return typeof(string);
            if (type == typeof(TimeOnly)) return typeof(TimeSpan);
            return type;
        }

        // Thêm mới: Mã hóa SQL NULL theo đúng kiểu dữ liệu, tránh SQL Server tự chuyển nvarchar sang varbinary.
        private static void WriteTypedNullRpcParam(MemoryStream ms, SqlServerParameter p)
        {
            WriteRpcParamHeader(ms, p.Name);
            Type? type = NormalizeParameterType(p.DeclaredType);

            if (type == typeof(byte[]))
            {
                ms.WriteByte(TypeBigVarBinary);
                WriteUInt16(ms, IsMaxBinary(p.Size) ? (ushort)0xFFFF : (ushort)GetBinaryLength(p.Size, 8000));
                WriteUInt16(ms, 0xFFFF);
            }
            else if (type == typeof(bool))
            {
                ms.WriteByte(TypeBitN); ms.WriteByte(1); ms.WriteByte(0);
            }
            else if (type == typeof(byte) || type == typeof(short) || type == typeof(int) || type == typeof(long))
            {
                ms.WriteByte(TypeIntN);
                ms.WriteByte((byte)(type == typeof(byte) ? 1 : type == typeof(short) ? 2 : type == typeof(int) ? 4 : 8));
                ms.WriteByte(0);
            }
            else if (type == typeof(float) || type == typeof(double))
            {
                ms.WriteByte(TypeFloatN); ms.WriteByte((byte)(type == typeof(float) ? 4 : 8)); ms.WriteByte(0);
            }
            else if (type == typeof(decimal))
            {
                ms.WriteByte(TypeDecimalN); ms.WriteByte(17); ms.WriteByte(38); ms.WriteByte(10); ms.WriteByte(0);
            }
            else if (type == typeof(Guid))
            {
                ms.WriteByte(TypeGuid); ms.WriteByte(16); ms.WriteByte(0);
            }
            else if (type == typeof(DateTime) || type == typeof(DateTimeOffset) || type == typeof(TimeSpan))
            {
                ms.WriteByte(type == typeof(DateTime) ? TypeDateTime2 : type == typeof(DateTimeOffset) ? TypeDateTimeOffset : TypeTime);
                ms.WriteByte(7); ms.WriteByte(0);
            }
            else if (type == typeof(DateOnly))
            {
                ms.WriteByte(TypeDate); ms.WriteByte(0);
            }
            else
            {
                // Giữ hành vi cũ cho NULL không có kiểu khai báo.
                ms.WriteByte(TypeNVarChar);
                bool isMax = p.Size == -1 || p.Size > 4000;
                WriteUInt16(ms, isMax ? (ushort)0xFFFF : (ushort)(p.Size > 0 ? p.Size.Value * 2 : 8000));
                ms.Write(_defaultCollation);
                if (isMax) WriteUInt64(ms, ulong.MaxValue);
                else WriteUInt16(ms, 0xFFFF);
            }
        }

        // Thêm mới: Kích thước -1 biểu thị kiểu MAX; không cho khai báo ngắn hơn dữ liệu thực tế.
        private static bool IsMaxBinary(int? size) => size == -1 || size > 8000;
        private static int GetBinaryLength(int? size, int actualLength)
            => size is > 0 ? Math.Max(size.Value, actualLength) : Math.Max(1, actualLength);
        private static int GetStringLength(int? size, int actualLength)
            => size is > 0 ? Math.Max(size.Value, actualLength) : Math.Max(1, actualLength);

        private static void WriteRpcParamHeader(MemoryStream ms, string? name)
        {
            if (string.IsNullOrEmpty(name))
            {
                ms.WriteByte(0); // Positional parameter
            }
            else
            {
                byte[] nameBytes = Encoding.Unicode.GetBytes(name);
                if (name.Length > 128)
                    throw new ArgumentException($"Tên tham số SQL quá dài: '{name}'.");
                ms.WriteByte((byte)name.Length);
                ms.Write(nameBytes);
            }
            ms.WriteByte(0x00); // StatusFlags: Input parameter
        }

        // Sửa: Hỗ trợ kích thước tùy chọn để đồng nhất khai báo và dữ liệu gửi đi.
        private static void WriteNVarCharRpcParam(MemoryStream ms, string? name, string value, int? size = null)
        {
            WriteRpcParamHeader(ms, name);
            byte[] utf16 = Encoding.Unicode.GetBytes(value);
            ms.WriteByte(TypeNVarChar);

            if (value.Length > 4000 || size == -1 || size > 4000)
            {
                // Dùng định dạng PLP cho NVARCHAR(MAX)
                WriteUInt16(ms, 0xFFFF);
                ms.Write(_defaultCollation);
                WritePlpValue(ms, utf16);
            }
            else
            {
                // Sửa: Dùng độ dài đã khai báo nếu người gọi chỉ định kích thước lớn hơn.
                ushort maxByteLen = (ushort)(GetStringLength(size, value.Length) * 2);
                WriteUInt16(ms, maxByteLen);
                ms.Write(_defaultCollation);
                WriteUInt16(ms, (ushort)utf16.Length);
                ms.Write(utf16);
            }
        }

        // Sửa: Hỗ trợ kích thước tùy chọn và VARBINARY(MAX) cho dữ liệu nhị phân.
        private static void WriteVarBinaryRpcParam(MemoryStream ms, string name, byte[] value, int? size = null)
        {
            WriteRpcParamHeader(ms, name);
            ms.WriteByte(TypeBigVarBinary);
            if (value.Length > 8000 || IsMaxBinary(size))
            {
                WriteUInt16(ms, 0xFFFF);
                WritePlpValue(ms, value);
            }
            else
            {
                // Sửa: Đồng bộ độ dài TDS với khai báo của sp_executesql.
                WriteUInt16(ms, (ushort)GetBinaryLength(size, value.Length));
                WriteUInt16(ms, (ushort)value.Length);
                ms.Write(value);
            }
        }

        private static void WriteDecimalRpcParam(MemoryStream ms, string name, decimal value)
        {
            // Chuẩn hóa về scale 10 để khớp khai báo decimal(38,10)
            WriteRpcParamHeader(ms, name);
            ms.WriteByte(TypeDecimalN);
            ms.WriteByte(17); // MaxLen
            ms.WriteByte(38); // Precision
            ms.WriteByte(10); // Scale

            int[] bits = decimal.GetBits(value);
            byte origScale = (byte)((bits[3] >> 16) & 0x7F);
            bool isNeg = (bits[3] & unchecked((int)0x80000000)) != 0;

            // Tính trị tuyệt đối * 10^(10 - origScale) bằng BigInteger tích hợp sẵn của .NET BCL
            var mag = new System.Numerics.BigInteger(
                new byte[]
                {
                    (byte)bits[0], (byte)(bits[0] >> 8), (byte)(bits[0] >> 16), (byte)(bits[0] >> 24),
                    (byte)bits[1], (byte)(bits[1] >> 8), (byte)(bits[1] >> 16), (byte)(bits[1] >> 24),
                    (byte)bits[2], (byte)(bits[2] >> 8), (byte)(bits[2] >> 16), (byte)(bits[2] >> 24),
                    0 // Đảm bảo không dấu (unsigned)
                });

            int diff = 10 - origScale;
            if (diff > 0) mag *= System.Numerics.BigInteger.Pow(10, diff);
            else if (diff < 0) mag /= System.Numerics.BigInteger.Pow(10, -diff);

            byte[] magBytes = mag.ToByteArray(isUnsigned: true, isBigEndian: false);
            byte[] payload = new byte[17];
            payload[0] = isNeg ? (byte)0 : (byte)1;
            Buffer.BlockCopy(magBytes, 0, payload, 1, Math.Min(16, magBytes.Length));

            ms.WriteByte(17);
            ms.Write(payload);
        }

        private static void WriteDateTime2RpcParam(MemoryStream ms, string name, DateTime dt)
        {
            WriteRpcParamHeader(ms, name);
            ms.WriteByte(TypeDateTime2);
            ms.WriteByte(7); // Scale = 7 (100ns ticks)
            ms.WriteByte(8); // 5 byte time + 3 byte date

            long timeTicks = dt.TimeOfDay.Ticks;
            for (int i = 0; i < 5; i++)
                ms.WriteByte((byte)((timeTicks >> (8 * i)) & 0xFF));

            int days = (int)(dt.Date - DateTime.MinValue).TotalDays;
            ms.WriteByte((byte)(days & 0xFF));
            ms.WriteByte((byte)((days >> 8) & 0xFF));
            ms.WriteByte((byte)((days >> 16) & 0xFF));
        }

        private static void WriteDateTimeOffsetRpcParam(MemoryStream ms, string name, DateTimeOffset dto)
        {
            WriteRpcParamHeader(ms, name);
            ms.WriteByte(TypeDateTimeOffset);
            ms.WriteByte(7); // Scale = 7
            ms.WriteByte(10); // 5 byte UTC time + 3 byte UTC date + 2 byte offset minutes

            DateTime utc = dto.UtcDateTime;
            long timeTicks = utc.TimeOfDay.Ticks;
            for (int i = 0; i < 5; i++)
                ms.WriteByte((byte)((timeTicks >> (8 * i)) & 0xFF));

            int days = (int)(utc.Date - DateTime.MinValue).TotalDays;
            ms.WriteByte((byte)(days & 0xFF));
            ms.WriteByte((byte)((days >> 8) & 0xFF));
            ms.WriteByte((byte)((days >> 16) & 0xFF));
            WriteInt16(ms, (short)dto.Offset.TotalMinutes);
        }

        private static void WriteTimeRpcParam(MemoryStream ms, string name, TimeSpan ts)
        {
            WriteRpcParamHeader(ms, name);
            ms.WriteByte(TypeTime);
            ms.WriteByte(7); // Scale = 7
            ms.WriteByte(5);
            long ticks = ts.Ticks;
            for (int i = 0; i < 5; i++)
                ms.WriteByte((byte)((ticks >> (8 * i)) & 0xFF));
        }

        private static void WritePlpValue(MemoryStream ms, byte[] data)
        {
            WriteUInt64(ms, (ulong)data.Length);
            if (data.Length > 0)
            {
                WriteInt32(ms, data.Length);
                ms.Write(data);
            }
            WriteInt32(ms, 0); // PLP terminator
        }

        private static byte[]? ReadPlpBytes(ReadOnlySpan<byte> data, ref int pos)
        {
            ulong totalLen = BinaryPrimitives.ReadUInt64LittleEndian(data.Slice(pos, 8));
            pos += 8;
            if (totalLen == 0xFFFFFFFFFFFFFFFFUL)
                return null;

            using var ms = new MemoryStream();
            while (true)
            {
                uint chunkLen = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(pos, 4));
                pos += 4;
                if (chunkLen == 0)
                    break;
                ms.Write(data.Slice(pos, (int)chunkLen));
                pos += (int)chunkLen;
            }
            return ms.ToArray();
        }

        private static decimal ReadMoney8(ReadOnlySpan<byte> data, ref int pos)
        {
            int hi = ReadInt32(data, ref pos);
            uint lo = (uint)ReadInt32(data, ref pos);
            long combined = ((long)hi << 32) | lo;
            return combined / 10000m;
        }

        private static DateTime ReadSmallDateTime(ReadOnlySpan<byte> data, ref int pos)
        {
            ushort days = ReadUInt16(data, ref pos);
            ushort minutes = ReadUInt16(data, ref pos);
            return _sqlDateEpoch.AddDays(days).AddMinutes(minutes);
        }

        private static DateTime ReadDateTime8(ReadOnlySpan<byte> data, ref int pos)
        {
            int days = ReadInt32(data, ref pos);
            uint ticks300 = (uint)ReadInt32(data, ref pos);
            double ms = ticks300 * (1000.0 / 300.0);
            return _sqlDateEpoch.AddDays(days).AddMilliseconds(Math.Round(ms));
        }

        private static TimeSpan ReadTimeSpan(ReadOnlySpan<byte> data, ref int pos, int byteLen, byte scale)
        {
            long val = 0;
            for (int i = 0; i < byteLen; i++)
                val |= (long)data[pos + i] << (8 * i);
            pos += byteLen;

            long multiplier = scale switch
            {
                0 => 10_000_000L,
                1 => 1_000_000L,
                2 => 100_000L,
                3 => 10_000L,
                4 => 1_000L,
                5 => 100L,
                6 => 10L,
                _ => 1L
            };
            return TimeSpan.FromTicks(val * multiplier);
        }

        private static decimal ReadDecimal(ReadOnlySpan<byte> data, ref int pos, int len, byte scale)
        {
            bool isPositive = data[pos] != 0;
            int intBytes = len - 1;
            Span<int> words = stackalloc int[4];
            for (int i = 0; i < intBytes && i < 16; i += 4)
            {
                words[i / 4] = BinaryPrimitives.ReadInt32LittleEndian(data.Slice(pos + 1 + i, 4));
            }
            pos += len;

            // .NET decimal dùng 96-bit (3 từ 32-bit); nếu vượt quá sẽ thử chuyển qua BigInteger
            if (words[3] == 0)
                return new decimal(words[0], words[1], words[2], !isPositive, scale);

            var big = new System.Numerics.BigInteger(data.Slice(pos - intBytes, intBytes), isUnsigned: true, isBigEndian: false);
            decimal res = (decimal)big / (decimal)Math.Pow(10, scale);
            return isPositive ? res : -res;
        }

        private static byte ReadByte(ReadOnlySpan<byte> data, ref int pos) => data[pos++];
        private static short ReadInt16(ReadOnlySpan<byte> data, ref int pos) { short v = BinaryPrimitives.ReadInt16LittleEndian(data.Slice(pos, 2)); pos += 2; return v; }
        private static ushort ReadUInt16(ReadOnlySpan<byte> data, ref int pos) { ushort v = BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(pos, 2)); pos += 2; return v; }
        private static int ReadInt32(ReadOnlySpan<byte> data, ref int pos) { int v = BinaryPrimitives.ReadInt32LittleEndian(data.Slice(pos, 4)); pos += 4; return v; }
        private static long ReadInt64(ReadOnlySpan<byte> data, ref int pos) { long v = BinaryPrimitives.ReadInt64LittleEndian(data.Slice(pos, 8)); pos += 8; return v; }

        public static string ReadBVarChar(ReadOnlySpan<byte> data, ref int pos)
        {
            int charCount = ReadByte(data, ref pos);
            int byteCount = charCount * 2;
            string s = Encoding.Unicode.GetString(data.Slice(pos, byteCount));
            pos += byteCount;
            return s;
        }

        public static string ReadUsVarChar(ReadOnlySpan<byte> data, ref int pos)
        {
            int charCount = ReadUInt16(data, ref pos);
            int byteCount = charCount * 2;
            string s = Encoding.Unicode.GetString(data.Slice(pos, byteCount));
            pos += byteCount;
            return s;
        }

        private static void SkipBVarChar(ReadOnlySpan<byte> data, ref int pos) => pos += ReadByte(data, ref pos) * 2;
        private static void SkipUsVarChar(ReadOnlySpan<byte> data, ref int pos) => pos += ReadUInt16(data, ref pos) * 2;

        private static void WriteInt16(MemoryStream ms, short v) { Span<byte> b = stackalloc byte[2]; BinaryPrimitives.WriteInt16LittleEndian(b, v); ms.Write(b); }
        private static void WriteUInt16(MemoryStream ms, ushort v) { Span<byte> b = stackalloc byte[2]; BinaryPrimitives.WriteUInt16LittleEndian(b, v); ms.Write(b); }
        private static void WriteInt32(MemoryStream ms, int v) { Span<byte> b = stackalloc byte[4]; BinaryPrimitives.WriteInt32LittleEndian(b, v); ms.Write(b); }
        private static void WriteInt64(MemoryStream ms, long v) { Span<byte> b = stackalloc byte[8]; BinaryPrimitives.WriteInt64LittleEndian(b, v); ms.Write(b); }
        private static void WriteUInt64(MemoryStream ms, ulong v) { Span<byte> b = stackalloc byte[8]; BinaryPrimitives.WriteUInt64LittleEndian(b, v); ms.Write(b); }
    }
}
