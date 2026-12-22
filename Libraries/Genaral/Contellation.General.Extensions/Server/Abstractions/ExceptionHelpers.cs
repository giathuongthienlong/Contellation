namespace Contellation.General.Extensions.Server
{
    internal static class ExceptionHelpers
    {
        internal static bool IsRecoverableException(Exception exception)
        {
            static bool IsFatal(Exception ex) =>
                ex is OutOfMemoryException or StackOverflowException or
                    AccessViolationException or ThreadAbortException;

            if (IsFatal(exception))
            {
                return false;
            }

            try
            {
                Stack<Exception> pending = new();
                while (true)
                {
                    if (exception is AggregateException aggregate)
                    {
                        foreach (Exception inner in aggregate.InnerExceptions)
                        {
                            pending.Push(inner);
                        }
                    }
                    else if (exception.InnerException is Exception inner)
                    {
                        pending.Push(inner);
                    }

                    if (pending.Count == 0)
                    {
                        return true;
                    }

                    exception = pending.Pop();
                    if (IsFatal(exception))
                    {
                        return false;
                    }
                }
            }
            catch (Exception ex) when (ex is OutOfMemoryException or StackOverflowException)
            {
                // Exception-tree traversal may itself exhaust memory; never recover in that case.
                return false;
            }
        }
    }
}
