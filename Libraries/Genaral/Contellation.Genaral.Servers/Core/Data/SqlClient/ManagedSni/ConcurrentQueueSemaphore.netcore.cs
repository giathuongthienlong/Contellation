#if NET
using System.Collections.Concurrent;

namespace Core.Data.SqlClient.ManagedSni
{
    internal sealed partial class ConcurrentQueueSemaphore
    {
        private readonly SemaphoreSlim _semaphore;
        private readonly ConcurrentQueue<TaskCompletionSource<bool>> _queue;

        public ConcurrentQueueSemaphore(int initialCount)
        {
            _semaphore = new SemaphoreSlim(initialCount);
            _queue = new ConcurrentQueue<TaskCompletionSource<bool>>();
        }

        public Task WaitAsync(CancellationToken cancellationToken)
        {
            if (_semaphore.Wait(0, cancellationToken))
            {
                return Task.CompletedTask;
            }
            else
            {
                var tcs = new TaskCompletionSource<bool>();
                _queue.Enqueue(tcs);
                _semaphore.WaitAsync().ContinueWith(
                    continuationAction: static (Task task, object state) =>
                    {
                        ConcurrentQueue<TaskCompletionSource<bool>> queue = (ConcurrentQueue<TaskCompletionSource<bool>>)state;
                        if (queue.TryDequeue(out TaskCompletionSource<bool> popped))
                        {
                            popped.SetResult(true);
                        }
                    },
                    state: _queue,
                    cancellationToken: cancellationToken
                );
                return tcs.Task;
            }
        }

        public void Release()
        {
            _semaphore.Release();
        }
    }
}

#endif