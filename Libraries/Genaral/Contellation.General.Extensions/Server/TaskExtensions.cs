#if NETFRAMEWORK

#nullable enable
namespace System.Threading.Tasks;
{
    internal static class TaskExtensions
    {
        public static Task WaitAsync(this Task task, CancellationToken cancellationToken) =>
            task.WaitAsync(Timeout.InfiniteTimeSpan, TimeProvider.System, cancellationToken);
    }
}

#endif