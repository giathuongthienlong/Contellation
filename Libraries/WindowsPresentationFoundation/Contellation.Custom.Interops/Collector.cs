namespace Contellation.Custom.Interops
{
    public static class Collector
    {
        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): HandleTypes → _handleTypes, HandleTypeCount → _handleTypeCount, HandleMutex → _handleMutex. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private static HandleType[] _handleTypes;
        private static int _handleTypeCount;

        private static readonly object _handleMutex = new();

        public static IntPtr Add(IntPtr handle, int type)
        {
            _handleTypes[type - 1].Add();
            return handle;
        }

        [System.Security.SecuritySafeCritical]
        public static SafeHandle Add(SafeHandle handle, int type)
        {
            _handleTypes[type - 1].Add();
            return handle;
        }

        public static void Add(int type)
        {
            _handleTypes[type - 1].Add();
        }

        public static int RegisterType(string typeName, int expense, int initialThreshold)
        {
            lock (_handleMutex)
            {
                if (_handleTypeCount == 0 || _handleTypeCount == _handleTypes.Length)
                {
                    HandleType[] newTypes = new HandleType[_handleTypeCount + 10];
                    if (_handleTypes != null)
                    {
                        Array.Copy(_handleTypes, 0, newTypes, 0, _handleTypeCount);
                    }
                    _handleTypes = newTypes;
                }

                _handleTypes[_handleTypeCount++] = new HandleType(expense, initialThreshold);
                return _handleTypeCount;
            }
        }

        public static IntPtr Remove(IntPtr handle, int type)
        {
            _handleTypes[type - 1].Remove();
            return handle;
        }

        [System.Security.SecuritySafeCritical]
        public static SafeHandle Remove(SafeHandle handle, int type)
        {
            _handleTypes[type - 1].Remove();
            return handle;
        }

        public static void Remove(int type)
        {
            _handleTypes[type - 1].Remove();
        }

        public class HandleType
        {
            private readonly int _initialThreshHold;
            private int _threshHold;
            private int _handleCount;
            private readonly int _deltaPercent;

            public HandleType(int expense, int initialThreshHold)
            {
                _initialThreshHold = initialThreshHold;
                _threshHold = initialThreshHold;
                _deltaPercent = 100 - expense;
            }

            public void Add()
            {
                lock (this)
                {
                    _handleCount++;
                    var performCollect = NeedCollection();

                    if (!performCollect)
                    {
                        return;
                    }
                }

                GC.Collect();

                var sleep = (100 - _deltaPercent) / 4;
                System.Threading.Thread.Sleep(sleep);
            }

            public bool NeedCollection()
            {

                if (_handleCount > _threshHold)
                {
                    _threshHold = _handleCount + _handleCount * _deltaPercent / 100;
                    return true;
                }

                var oldThreshHold = 100 * _threshHold / (100 + _deltaPercent);
                if (oldThreshHold >= _initialThreshHold && _handleCount < (int)(oldThreshHold * .9F))
                {
                    _threshHold = oldThreshHold;
                }

                return false;
            }

            public void Remove()
            {
                lock (this)
                {
                    _handleCount--;

                    _handleCount = Math.Max(0, _handleCount);
                }
            }
        }
    }
}
