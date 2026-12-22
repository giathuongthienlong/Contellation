using Contellation.General.Interfaces.Server;
using System.Buffers.Binary;
using System.Data.SqlTypes;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text.Json;

namespace Contellation.Genaral.Structs.Servers
{
    public readonly struct SqlVector<T> : INullable, In_SqlVector where T : unmanaged
    {
        #region Constants

        private const byte VecHeaderMagicNo = 0xA9;
        private const byte VecVersionNo = 0x01;

        private const int VecHeaderLengthOffset = 2;
        private const int VecHeaderElementTypeOffset = TdsEnums.VECTOR_ELEMENT_TYPE_OFFSET;

        #endregion

        #region Fields

        private readonly byte _elementType;
        private readonly byte _elementSize;
        private readonly byte[] _tdsBytes;
        private readonly int _size;

        #endregion

        #region Constructors

        private SqlVector(int length, bool validateLength)
        {
            (_elementType, _elementSize, int maxElements) = GetTypeFieldsOrThrow();
            if (length < 0 || (validateLength && length > maxElements))
            {
                throw ADP.InvalidArraySize(nameof(length));
            }

            IsNull = true;

            Length = length;
            _size = TdsEnums.VECTOR_HEADER_SIZE + (_elementSize * Length);

            _tdsBytes = Array.Empty<byte>();
            Memory = new();
        }

        public static SqlVector<T> CreateNull(int length) => new(length, validateLength: true);

        internal static SqlVector<T> CreateNullFromServer(int length) => new(length, validateLength: false);

        public SqlVector(ReadOnlyMemory<T> memory) : this(memory, validateLength: true)
        {
        }

        private SqlVector(ReadOnlyMemory<T> memory, bool validateLength)
        {
            (_elementType, _elementSize, int maxElements) = GetTypeFieldsOrThrow();
            if (validateLength && memory.Length > maxElements)
            {
                throw ADP.InvalidArraySize(nameof(memory));
            }

            IsNull = false;

            Length = memory.Length;
            _size = TdsEnums.VECTOR_HEADER_SIZE + (_elementSize * Length);

            _tdsBytes = MakeTdsBytes(memory);
            Memory = memory;
        }

        private SqlVector(byte[] tdsBytes)
        {
            (_elementType, _elementSize, _) = GetTypeFieldsOrThrow();

            (Length, _size) = GetCountsOrThrow(tdsBytes);

            IsNull = false;

            _tdsBytes = tdsBytes;
            Memory = new(MakeArray());
        }

        #endregion

        #region Methods

        internal string GetString()
        {
            if (IsNull)
            {
                return SQLMessage.NullString();
            }
#if NET
            if (typeof(T) == typeof(Half))
            {
                ReadOnlySpan<Half> elements = ((ReadOnlyMemory<Half>)(object)Memory).Span;
                float[] widened = new float[elements.Length];

                for (int i = 0; i < elements.Length; i++)
                {
                    widened[i] = (float)elements[i];
                }

                return JsonSerializer.Serialize(widened, SqlClientJsonSerializerContext.Default.SingleArray);
            }
#endif

            return JsonSerializer.Serialize(
                (ReadOnlyMemory<float>)(object)Memory,
                SqlClientJsonSerializerContext.Default.ReadOnlyMemorySingle);
        }

        internal static SqlVector<T> FromTdsPayload(byte[] tdsBytes, bool allowWidening = true)
        {
            if (!allowWidening)
            {
                return new SqlVector<T>(tdsBytes);
            }

            ThrowIfHeaderInvalid(tdsBytes);
            ThrowIfNotConvertibleFrom(tdsBytes[VecHeaderElementTypeOffset]);

            if (tdsBytes[VecHeaderElementTypeOffset] == ElementTypeOf())
            {
                return new SqlVector<T>(tdsBytes);
            }

            return new SqlVector<T>(WidenFloat16Payload(tdsBytes), validateLength: false);
        }

        internal static SqlVector<T> Parse(string json)
        {
            if (typeof(T) != typeof(float))
            {
                throw SQL.VectorTypeNotSupported(typeof(T).FullName);
            }

            try
            {
                float[]? values = JsonSerializer.Deserialize(
                    json, SqlClientJsonSerializerContext.Default.SingleArray);
                return new SqlVector<T>((T[]?)(object?)values);
            }
            catch (Exception ex) when (ex is ArgumentNullException || ex is JsonException)
            {
                throw ADP.InvalidJsonStringForVector(json, ex);
            }
        }

        internal static void ThrowIfNotConvertibleFrom(byte payloadElementType)
        {
            byte targetElementType = ElementTypeOf();

            if (payloadElementType == targetElementType)
            {
                return;
            }

            // Widening is exact, so it is performed implicitly. Narrowing is lossy and never is.
            if (payloadElementType == (byte)MetaType.SqlVectorElementType.Float16 &&
                targetElementType == (byte)MetaType.SqlVectorElementType.Float32)
            {
                return;
            }

            throw SQL.VectorTypeNotSupported(typeof(T).FullName);
        }

        private static void ThrowIfHeaderInvalid(byte[] tdsBytes)
        {
            if (tdsBytes.Length < TdsEnums.VECTOR_HEADER_SIZE ||
                tdsBytes[0] != VecHeaderMagicNo ||
                tdsBytes[1] != VecVersionNo)
            {
                throw ADP.InvalidVectorHeader();
            }
        }

        private static byte ElementTypeOf()
        {
            (byte elementType, _, _) = GetTypeFieldsOrThrow();

            return elementType;
        }

        private static ReadOnlyMemory<T> WidenFloat16Payload(byte[] tdsBytes)
        {
            const int Float16ElementSize = 2;

            int length = BinaryPrimitives.ReadUInt16LittleEndian(tdsBytes.AsSpan(VecHeaderLengthOffset));

            if (tdsBytes.Length != TdsEnums.VECTOR_HEADER_SIZE + (Float16ElementSize * length))
            {
                throw ADP.InvalidVectorHeader();
            }

            float[] widened = new float[length];

            for (int i = 0, currPosition = TdsEnums.VECTOR_HEADER_SIZE; i < length; i++, currPosition += Float16ElementSize)
            {
                widened[i] = Float16Converter.ToSingle(
                    BinaryPrimitives.ReadUInt16LittleEndian(tdsBytes.AsSpan(currPosition)));
            }

            return (ReadOnlyMemory<T>)(object)new ReadOnlyMemory<float>(widened);
        }

        #endregion

        #region Properties

        public bool IsNull { get; }

        public static SqlVector<T>? Null => null;

        public int Length { get; }

        public ReadOnlyMemory<T> Memory { get; }

        #endregion

        #region ISqlVector Internal Properties
        byte ISqlVector.ElementType => _elementType;
        byte ISqlVector.ElementSize => _elementSize;
        byte[] ISqlVector.VectorPayload => _tdsBytes;
        int ISqlVector.Size => _size;

        #endregion

        #region Helpers

        private static (byte, byte, int) GetTypeFieldsOrThrow()
        {
            if (!MetaType.TryGetVectorElementType(typeof(SqlVector<T>), out byte elementType))
            {
                throw SQL.VectorTypeNotSupported(typeof(T).FullName);
            }
            byte elementSize = (byte)MetaType.GetVectorElementSize(elementType);
            int maxSize = (TdsEnums.MAXSIZE - TdsEnums.VECTOR_HEADER_SIZE) / elementSize;

            return (elementType, elementSize, maxSize);
        }

        private byte[] MakeTdsBytes(ReadOnlyMemory<T> values)
        {
            Debug.Assert(Length <= ushort.MaxValue);

            byte[] result = new byte[_size];
            ReadOnlySpan<T> valueSpan = values.Span;

            // Header Bytes
            result[0] = VecHeaderMagicNo;
            result[1] = VecVersionNo;
            BinaryPrimitives.WriteUInt16LittleEndian(result.AsSpan(VecHeaderLengthOffset), (ushort)Length);
            result[VecHeaderElementTypeOffset] = _elementType;
            result[5] = 0x00;
            result[6] = 0x00;
            result[7] = 0x00;

            if (BitConverter.IsLittleEndian)
            {
                ReadOnlySpan<byte> valuesAsBytes = MemoryMarshal.AsBytes(valueSpan);

                valuesAsBytes.CopyTo(result.AsSpan(TdsEnums.VECTOR_HEADER_SIZE));
            }
            else
            {
                if (typeof(T) == typeof(float))
                {
                    for (int i = 0, currPosition = TdsEnums.VECTOR_HEADER_SIZE; i < values.Length; i++, currPosition += _elementSize)
                    {
#if NET
                        BinaryPrimitives.WriteSingleLittleEndian(result.AsSpan(currPosition), (float)(object)valueSpan[i]);
#else
                    BinaryPrimitives.WriteInt32LittleEndian(result.AsSpan(currPosition), BitConverterCompatible.SingleToInt32Bits((float)(object)valueSpan[i]));
#endif
                    }
                }
#if NET
                else if (typeof(T) == typeof(Half))
                {
                    for (int i = 0, currPosition = TdsEnums.VECTOR_HEADER_SIZE; i < values.Length; i++, currPosition += _elementSize)
                    {
                        BinaryPrimitives.WriteUInt16LittleEndian(
                            result.AsSpan(currPosition),
                            BitConverter.HalfToUInt16Bits((Half)(object)valueSpan[i]));
                    }
                }
#endif
            }

            return result;
        }

        private (int, int) GetCountsOrThrow(byte[] rawBytes)
        {
            if (
                rawBytes.Length < TdsEnums.VECTOR_HEADER_SIZE ||
                rawBytes[0] != VecHeaderMagicNo ||
                rawBytes[1] != VecVersionNo ||
                rawBytes[VecHeaderElementTypeOffset] != _elementType)
            {
                throw ADP.InvalidVectorHeader();
            }

            int length = BinaryPrimitives.ReadUInt16LittleEndian(rawBytes.AsSpan(VecHeaderLengthOffset));

            int size = TdsEnums.VECTOR_HEADER_SIZE + (_elementSize * length);

            if (rawBytes.Length != size)
            {
                throw ADP.InvalidVectorHeader();
            }

            return (length, size);
        }

        private T[] MakeArray()
        {
            if (_tdsBytes.Length == 0)
            {
                return Array.Empty<T>();
            }

            T[] result = new T[Length];

            if (BitConverter.IsLittleEndian)
            {
                Span<byte> valuesAsBytes = MemoryMarshal.AsBytes(result.AsSpan());

                _tdsBytes.AsSpan(TdsEnums.VECTOR_HEADER_SIZE).CopyTo(valuesAsBytes);
            }
            else
            {
                if (typeof(T) == typeof(float))
                {
                    for (int i = 0, currPosition = TdsEnums.VECTOR_HEADER_SIZE; i < Length; i++, currPosition += _elementSize)
                    {
#if NET
                        result[i] = (T)(object)BinaryPrimitives.ReadSingleLittleEndian(_tdsBytes.AsSpan(currPosition));
#else
                    result[i] = (T)(object)BitConverterCompatible.Int32BitsToSingle(BinaryPrimitives.ReadInt32LittleEndian(_tdsBytes.AsSpan(currPosition)));
#endif
                    }
                }
#if NET
                else if (typeof(T) == typeof(Half))
                {
                    for (int i = 0, currPosition = TdsEnums.VECTOR_HEADER_SIZE; i < Length; i++, currPosition += _elementSize)
                    {
                        result[i] = (T)(object)BitConverter.UInt16BitsToHalf(
                            BinaryPrimitives.ReadUInt16LittleEndian(_tdsBytes.AsSpan(currPosition)));
                    }
                }
#endif
            }

            return result;
        }

        #endregion
    }
}
