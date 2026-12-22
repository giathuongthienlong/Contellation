using Contellation.Genaral.Enums.Server.Parser;
using Core.Data.SqlClient.Parser;
using Core.Data.SqlClient.Parser.Tokens;
using Core.Data.SqlTypes;
using System.Data.SqlTypes;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Xml;

namespace Core.Data.SqlClient
{
    internal sealed class SqlCachedBuffer : INullable
    {
        public static readonly SqlCachedBuffer Null = new();
        private const int MaxChunkSize = 2048;

        private readonly List<byte[]> _cachedBytes;

        private SqlCachedBuffer() { }

        private SqlCachedBuffer(List<byte[]> cachedBytes)
        {
            _cachedBytes = cachedBytes;
        }

        internal List<byte[]> CachedBytes => _cachedBytes;

        internal static TdsOperationStatus TryCreate(TdsTypeInfo metadata, TdsParser parser, TdsParserStateObject stateObj, out SqlCachedBuffer buffer)
        {
            buffer = null;

            stateObj.RequestContinue(true);
            (bool canContinue, bool isStarting, bool isContinuing) = stateObj.GetSnapshotStatuses();

            List<byte[]> cachedBytes = null;
            if (canContinue && isContinuing)
            {
                cachedBytes = stateObj.TryTakeSnapshotStorage() as List<byte[]>;
                if (isStarting)
                {
                    cachedBytes = null;
                }
            }

            if (cachedBytes == null)
            {
                cachedBytes = new List<byte[]>();
            }

            TdsOperationStatus result = parser.TryPlpBytesLeft(stateObj, out ulong plplength);
            if (result != TdsOperationStatus.Done)
            {
                return result;
            }

            // For now we  only handle Plp data from the parser directly.
            Debug.Assert(metadata.MetaType.IsPlp, "SqlCachedBuffer call on a non-plp data");
            do
            {
                if (plplength == 0)
                {
                    break;
                }
                do
                {
                    bool returnAfterAdd = false;
                    int cb = (plplength > (ulong)MaxChunkSize) ? MaxChunkSize : (int)plplength;
                    byte[] byteArr = new byte[cb];
                    result = stateObj.TryReadPlpBytes(ref byteArr, 0, cb, out cb, canContinue, writeDataSizeToSnapshot: false, compatibilityMode: false);
                    if (result != TdsOperationStatus.Done)
                    {
                        if (result == TdsOperationStatus.NeedMoreData && canContinue && cb == byteArr.Length)
                        {
                            returnAfterAdd = true;
                        }
                        else
                        {
                            if (canContinue)
                            {
                                stateObj.SetSnapshotStorage(cachedBytes);
                            }
                            return result;
                        }
                    }

                    Debug.Assert(cb == byteArr.Length);
                    if (cachedBytes.Count == 0)
                    {
                        AddByteOrderMark(byteArr, cachedBytes);
                    }
                    cachedBytes.Add(byteArr);
                    plplength -= (ulong)cb;

                    if (returnAfterAdd)
                    {
                        stateObj.SetSnapshotStorage(cachedBytes);
                        return result;
                    }

                } while (plplength > 0);

                result = parser.TryPlpBytesLeft(stateObj, out plplength);
                if (result != TdsOperationStatus.Done)
                {
                    return result;
                }
            } while (plplength > 0);
            Debug.Assert(stateObj._longlen == 0 && stateObj._longlenleft == 0);

            buffer = new SqlCachedBuffer(cachedBytes);
            return TdsOperationStatus.Done;
        }

        private static void AddByteOrderMark(byte[] byteArr, List<byte[]> cachedBytes)
        {
            if ((byteArr.Length < 2) || (byteArr[0] != 0xDF) || (byteArr[1] != 0xFF))
            {
                Debug.Assert(cachedBytes.Count == 0);
                cachedBytes.Add(TdsEnums.XMLUNICODEBOMBYTES);
            }
        }

        internal Stream ToStream()
        {
            return new SqlCachedStream(this);
        }

        public override string ToString()
        {
            if (IsNull)
            {
                throw new SqlNullValueException();
            }

            if (_cachedBytes.Count == 0)
            {
                return string.Empty;
            }
            SqlXml sxml = new(ToStream());
            return sxml.Value;
        }

        internal SqlString ToSqlString()
        {
            if (IsNull)
            {
                return SqlString.Null;
            }

            string str = ToString();
            return new SqlString(str);
        }

        internal SqlXml ToSqlXml()
        {
            SqlXml sx = new(ToStream());
            return sx;
        }

        [MethodImpl(MethodImplOptions.NoInlining)]
        internal XmlReader ToXmlReader()
        {
            return SqlTypeWorkarounds.SqlXmlCreateSqlXmlReader(ToStream(), closeInput: false, async: false);
        }

        public bool IsNull => _cachedBytes == null;
    }
}
