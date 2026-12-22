namespace Contellation.Genaral.Structs.Servers
{
    internal ref struct DisposableTemporaryOnStack<T>
    where T : IDisposable
    {
        private T _value;
        private bool _hasValue;

        public void Set(T value)
        {
            _value = value;
            _hasValue = true;
        }

        public T Take()
        {
            T value = _value;
            _value = default;
            _hasValue = false;
            return value;
        }

        public void Dispose()
        {
            if (_hasValue)
            {
                _value.Dispose();
                _value = default;
                _hasValue = false;
            }
        }
    }
}
