namespace Core.Data.SqlClient
{
    internal abstract class AAsyncCallContext<TOwner, TTask, TDisposable> : AAsyncBaseCallContext<TOwner, TTask>
        where TOwner : class
        where TDisposable : IDisposable
    {
        protected TDisposable _disposable;

        protected AAsyncCallContext() { }

        protected AAsyncCallContext(TOwner owner, TaskCompletionSource<TTask> source, TDisposable disposable = default)
        {
            Set(owner, source, disposable);
        }

        protected void Set(TOwner owner, TaskCompletionSource<TTask> source, TDisposable disposable = default)
        {
            base.Set(owner, source);
            _disposable = disposable;
        }

        protected override void DisposeCore()
        {
            TDisposable copyDisposable = _disposable;
            _disposable = default;
            copyDisposable?.Dispose();
        }
    }

    internal abstract class AAsyncBaseCallContext<TOwner, TTask>
    {
        protected TOwner _owner;
        protected TaskCompletionSource<TTask> _source;
        protected bool _isDisposed;

        protected AAsyncBaseCallContext() { }

        protected void Set(TOwner owner, TaskCompletionSource<TTask> source)
        {
            _owner = owner ?? throw new ArgumentNullException(nameof(owner));
            _source = source ?? throw new ArgumentNullException(nameof(source));
            _isDisposed = false;
        }

        protected void ClearCore()
        {
            _source = null;
            _owner = default;
            try
            {
                DisposeCore();
            }
            finally
            {
                _isDisposed = true;
            }
        }

        protected abstract void DisposeCore();

        protected virtual void Clear()
        {
        }

        protected virtual void AfterCleared(TOwner owner)
        {
        }

        public void Dispose()
        {
            if (!_isDisposed)
            {
                TOwner owner = _owner;
                try
                {
                    Clear();
                }
                finally
                {
                    ClearCore();
                }
                AfterCleared(owner);
            }
        }
    }
}
