using Contellation.General.Interfaces.Server;
using Core.Data.Common;
using System.Diagnostics;

namespace Core.Data.SqlClient.Server
{
    internal class SmiSettersStream : Stream
    {
        private In_TypedSettersV3 _setters;
        private int _ordinal;
        private long _lengthWritten;
        private SmiMetaData _metaData;

        internal SmiSettersStream(In_TypedSettersV3 setters, int ordinal, SmiMetaData metaData)
        {
            Debug.Assert(setters != null);
            Debug.Assert(0 <= ordinal);
            Debug.Assert(metaData != null);

            _setters = setters;
            _ordinal = ordinal;
            _lengthWritten = 0;
            _metaData = metaData;
        }

        public override bool CanRead
        {
            get
            {
                return false;
            }
        }

        public override bool CanSeek
        {
            get
            {
                return false;
            }
        }

        public override bool CanWrite
        {
            get
            {
                return true;
            }
        }

        public override long Length
        {
            get
            {
                return _lengthWritten;
            }
        }

        public override long Position
        {
            get
            {
                return _lengthWritten;
            }
            set
            {
                throw SQL.StreamSeekNotSupported();
            }
        }

        public override void Flush()
        {
            _lengthWritten = ValueUtilsSmi.SetBytesLength(_setters, _ordinal, _metaData, _lengthWritten);
        }

        public override long Seek(long offset, SeekOrigin origin)
        {
            throw SQL.StreamSeekNotSupported();
        }

        public override void SetLength(long value)
        {
            if (value < 0)
            {
                throw ADP.ArgumentOutOfRange(nameof(value));
            }
            ValueUtilsSmi.SetBytesLength(_setters, _ordinal, _metaData, value);
        }

        public override int Read(byte[] buffer, int offset, int count)
        {
            throw SQL.StreamReadNotSupported();
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            _lengthWritten += ValueUtilsSmi.SetBytes(_setters, _ordinal, _metaData, _lengthWritten, buffer, offset, count);
        }
    }
}
