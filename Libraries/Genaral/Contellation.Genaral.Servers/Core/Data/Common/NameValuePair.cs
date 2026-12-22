using Core.Data.Common;
using System.Diagnostics;
using System.Runtime.Serialization;

namespace Contellation.Genaral.Servers.Data.Common
{
    [Serializable]
    internal sealed class NameValuePair
    {
        private readonly string _name;
        private readonly string _value;
        [OptionalField(VersionAdded = 2)]
        private readonly int _length;
        private NameValuePair _next;

        internal NameValuePair(string name, string value, int length)
        {
            Debug.Assert(!string.IsNullOrEmpty(name), "empty keyname");
            _name = name;
            _value = value;
            _length = length;
        }

        internal int Length
        {
            get
            {
                Debug.Assert(0 < _length, "NameValuePair zero Length usage");
                return _length;
            }
        }

        internal string Name => _name;
        internal string Value => _value;

        internal NameValuePair Next
        {
            get => _next;
            set
            {
                if (_next != null || value == null)
                {
                    throw ADP.InternalError(ADP.InternalErrorCode.NameValuePairNext);
                }
                _next = value;
            }
        }
    }
}
