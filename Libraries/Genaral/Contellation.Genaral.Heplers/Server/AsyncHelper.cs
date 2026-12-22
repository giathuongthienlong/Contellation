using System.Diagnostics;
using System.Runtime.ExceptionServices;

namespace Contellation.Genaral.Heplers.Server
{
    internal static class AsyncHelper
    {
        internal static void ContinueTask(
            Task taskToContinue,
            TaskCompletionSource<object?> taskCompletionSource,
            Action onSuccess,
            Action<Exception>? onFailure = null,
            Action? onCancellation = null)
        {
            ContinuationState continuationState = new ContinuationState(
                OnCancellation: onCancellation,
                OnFailure: onFailure,
                OnSuccess: onSuccess,
                TaskCompletionSource: taskCompletionSource);

            Task continuationTask = taskToContinue.ContinueWith(
                static (tsk, continuationState2) =>
                {
                    ContinuationState typedState = (ContinuationState)continuationState2!;

                    if (tsk.Exception != null)
                    {
                        Exception innerException = tsk.Exception.InnerException ?? tsk.Exception;
                        try
                        {
                            typedState.OnFailure?.Invoke(innerException);
                        }
                        finally
                        {
                            typedState.TaskCompletionSource.TrySetException(innerException);
                        }
                    }
                    else if (tsk.IsCanceled)
                    {
                        try
                        {
                            typedState.OnCancellation?.Invoke();
                        }
                        finally
                        {
                            typedState.TaskCompletionSource.TrySetCanceled();
                        }
                    }
                    else
                    {
                        try
                        {
                            typedState.OnSuccess();
                        }
                        catch (Exception e)
                        {
                            typedState.TaskCompletionSource.TrySetException(e);
                        }
                    }
                },
                state: continuationState,
                scheduler: TaskScheduler.Default);

            ObserveContinuationException(continuationTask);
        }

        internal static void ContinueTaskWithState<TState>(
            Task taskToContinue,
            TaskCompletionSource<object?> taskCompletionSource,
            TState state,
            Action<TState> onSuccess,
            Action<TState, Exception>? onFailure = null,
            Action<TState>? onCancellation = null)
            where TState : class
        {
            ContinuationState<TState> continuationState = new(
                OnCancellation: onCancellation,
                OnFailure: onFailure,
                OnSuccess: onSuccess,
                State: state,
                TaskCompletionSource: taskCompletionSource);

            Task continuationTask = taskToContinue.ContinueWith(
                static (task, continuationState2) =>
                {
                    ContinuationState<TState> typedState2 = (ContinuationState<TState>)continuationState2!;

                    if (task.Exception is not null)
                    {
                        Exception innerException = task.Exception.InnerException ?? task.Exception;
                        try
                        {
                            typedState2.OnFailure?.Invoke(typedState2.State, innerException);
                        }
                        finally
                        {
                            typedState2.TaskCompletionSource.TrySetException(innerException);
                        }
                    }
                    else if (task.IsCanceled)
                    {
                        try
                        {
                            typedState2.OnCancellation?.Invoke(typedState2.State);
                        }
                        finally
                        {
                            typedState2.TaskCompletionSource.TrySetCanceled();
                        }
                    }
                    else
                    {
                        try
                        {
                            typedState2.OnSuccess(typedState2.State);
                        }
                        catch (Exception e)
                        {
                            typedState2.TaskCompletionSource.TrySetException(e);
                        }
                    }
                },
                state: continuationState,
                scheduler: TaskScheduler.Default);

            // Explicitly follow up by observing any exception thrown during continuation
            ObserveContinuationException(continuationTask);
        }

        internal static void ContinueTaskWithState<TState1, TState2>(
            Task taskToContinue,
            TaskCompletionSource<object?> taskCompletionSource,
            TState1 state1,
            TState2 state2,
            Action<TState1, TState2> onSuccess,
            Action<TState1, TState2, Exception>? onFailure = null,
            Action<TState1, TState2>? onCancellation = null)
            where TState1 : class
            where TState2 : class
        {
            ContinuationState<TState1, TState2> continuationState = new(
                OnCancellation: onCancellation,
                OnFailure: onFailure,
                OnSuccess: onSuccess,
                State1: state1,
                State2: state2,
                TaskCompletionSource: taskCompletionSource);

            Task continuationTask = taskToContinue.ContinueWith(
                static (task, continuationState2) =>
                {
                    ContinuationState<TState1, TState2> typedState2 =
                        (ContinuationState<TState1, TState2>)continuationState2!;

                    if (task.Exception is not null)
                    {
                        Exception innerException = task.Exception.InnerException ?? task.Exception;
                        try
                        {
                            typedState2.OnFailure?.Invoke(typedState2.State1, typedState2.State2, innerException);
                        }
                        finally
                        {
                            typedState2.TaskCompletionSource.TrySetException(innerException);
                        }
                    }
                    else if (task.IsCanceled)
                    {
                        try
                        {
                            typedState2.OnCancellation?.Invoke(typedState2.State1, typedState2.State2);
                        }
                        finally
                        {
                            typedState2.TaskCompletionSource.TrySetCanceled();
                        }
                    }
                    else
                    {
                        try
                        {
                            typedState2.OnSuccess(typedState2.State1, typedState2.State2);
                        }
                        catch (Exception e)
                        {
                            typedState2.TaskCompletionSource.TrySetException(e);
                        }
                    }
                },
                state: continuationState,
                scheduler: TaskScheduler.Default);

            ObserveContinuationException(continuationTask);
        }

        internal static Task? CreateContinuationTask(
            Task? taskToContinue,
            Action onSuccess,
            Action<Exception>? onFailure = null,
            Action? onCancellation = null)
        {
            if (taskToContinue is null)
            {
                onSuccess();
                return null;
            }

            TaskCompletionSource<object?> taskCompletionSource = new();
            ContinuationState continuationState = new(
                OnCancellation: onCancellation,
                OnFailure: onFailure,
                OnSuccess: onSuccess,
                TaskCompletionSource: taskCompletionSource);

            Task continuationTask = taskToContinue.ContinueWith(
                static (task, continuationState2) =>
                {
                    ContinuationState typedState = (ContinuationState)continuationState2!;
                    if (task.Exception is not null)
                    {
                        Exception innerException = task.Exception.InnerException ?? task.Exception;
                        try
                        {
                            typedState.OnFailure?.Invoke(innerException);
                        }
                        finally
                        {
                            typedState.TaskCompletionSource.TrySetException(innerException);
                        }
                    }
                    else if (task.IsCanceled)
                    {
                        try
                        {
                            typedState.OnCancellation?.Invoke();
                        }
                        finally
                        {
                            typedState.TaskCompletionSource.TrySetCanceled();
                        }
                    }
                    else
                    {
                        try
                        {
                            typedState.OnSuccess();
                            typedState.TaskCompletionSource.TrySetResult(null);
                        }
                        catch (Exception e)
                        {
                            typedState.TaskCompletionSource.TrySetException(e);
                        }
                    }
                },
                state: continuationState,
                scheduler: TaskScheduler.Default);

            ObserveContinuationException(continuationTask);

            return taskCompletionSource.Task;
        }

        internal static Task? CreateContinuationTaskWithState<TState>(
            Task? taskToContinue,
            TState state,
            Action<TState> onSuccess,
            Action<TState, Exception>? onFailure = null,
            Action<TState>? onCancellation = null)
            where TState : class
        {
            if (taskToContinue is null)
            {
                onSuccess(state);
                return null;
            }

            TaskCompletionSource<object?> taskCompletionSource = new();
            ContinuationState<TState> continuationState = new(
                OnCancellation: onCancellation,
                OnFailure: onFailure,
                OnSuccess: onSuccess,
                State: state,
                TaskCompletionSource: taskCompletionSource);

            Task continuationTask = taskToContinue.ContinueWith(
                static (task, continuationState2) =>
                {
                    ContinuationState<TState> typedState2 = (ContinuationState<TState>)continuationState2!;

                    if (task.Exception is not null)
                    {
                        Exception innerException = task.Exception.InnerException ?? task.Exception;
                        try
                        {
                            typedState2.OnFailure?.Invoke(typedState2.State, innerException);
                        }
                        finally
                        {
                            typedState2.TaskCompletionSource.TrySetException(innerException);
                        }
                    }
                    else if (task.IsCanceled)
                    {
                        try
                        {
                            typedState2.OnCancellation?.Invoke(typedState2.State);
                        }
                        finally
                        {
                            typedState2.TaskCompletionSource.TrySetCanceled();
                        }
                    }
                    else
                    {
                        try
                        {
                            typedState2.OnSuccess(typedState2.State);
                            typedState2.TaskCompletionSource.TrySetResult(null);
                        }
                        catch (Exception e)
                        {
                            typedState2.TaskCompletionSource.TrySetException(e);
                        }
                    }

                },
                state: continuationState,
                scheduler: TaskScheduler.Default);

            ObserveContinuationException(continuationTask);

            return taskCompletionSource.Task;
        }

        internal static Task? CreateContinuationTaskWithState<TState1, TState2>(
            Task? taskToContinue,
            TState1 state1,
            TState2 state2,
            Action<TState1, TState2> onSuccess,
            Action<TState1, TState2, Exception>? onFailure = null,
            Action<TState1, TState2>? onCancellation = null)
            where TState1 : class
            where TState2 : class
        {
            if (taskToContinue is null)
            {
                onSuccess(state1, state2);
                return null;
            }

            TaskCompletionSource<object?> taskCompletionSource = new();
            ContinuationState<TState1, TState2> continuationState = new(
                OnCancellation: onCancellation,
                OnFailure: onFailure,
                OnSuccess: onSuccess,
                State1: state1,
                State2: state2,
                TaskCompletionSource: taskCompletionSource);

            Task continuationTask = taskToContinue.ContinueWith(
                static (task, continuationState2) =>
                {
                    ContinuationState<TState1, TState2> typedState2 =
                        (ContinuationState<TState1, TState2>)continuationState2!;

                    if (task.Exception is not null)
                    {
                        Exception innerException = task.Exception.InnerException ?? task.Exception;
                        try
                        {
                            typedState2.OnFailure?.Invoke(typedState2.State1, typedState2.State2, innerException);
                        }
                        finally
                        {
                            typedState2.TaskCompletionSource.TrySetException(innerException);
                        }
                    }
                    else if (task.IsCanceled)
                    {
                        try
                        {
                            typedState2.OnCancellation?.Invoke(typedState2.State1, typedState2.State2);
                        }
                        finally
                        {
                            typedState2.TaskCompletionSource.TrySetCanceled();
                        }
                    }
                    else
                    {
                        try
                        {
                            typedState2.OnSuccess(typedState2.State1, typedState2.State2);
                            typedState2.TaskCompletionSource.TrySetResult(null);
                        }
                        catch (Exception e)
                        {
                            typedState2.TaskCompletionSource.TrySetException(e);
                        }
                    }

                },
                state: continuationState,
                scheduler: TaskScheduler.Default);

            ObserveContinuationException(continuationTask);

            return taskCompletionSource.Task;
        }

        internal static void SetTimeoutException(
            TaskCompletionSource<object> taskCompletionSource,
            int timeoutInSeconds,
            Func<Exception> onTimeout,
            CancellationToken cancellationToken)
        {
            if (timeoutInSeconds <= 0)
            {
                return;
            }

            Task.Delay(TimeSpan.FromSeconds(timeoutInSeconds), cancellationToken)
                .ContinueWith(
                    task =>
                    {
                        if (!task.IsCanceled && !taskCompletionSource.Task.IsCompleted)
                        {
                            taskCompletionSource.TrySetException(onTimeout());
                        }
                    },
                    cancellationToken: CancellationToken.None,
                    continuationOptions: TaskContinuationOptions.ExecuteSynchronously,
                    scheduler: TaskScheduler.Default);
        }

        internal static void SetTimeoutExceptionWithState<TState>(
            TaskCompletionSource<object> taskCompletionSource,
            int timeoutInSeconds,
            TState state,
            Func<TState, Exception> onTimeout,
            CancellationToken cancellationToken)
            where TState : class
        {
            if (timeoutInSeconds <= 0)
            {
                return;
            }

            Task.Delay(TimeSpan.FromSeconds(timeoutInSeconds), cancellationToken)
                .ContinueWith(
                    (task, state2) =>
                    {
                        if (!task.IsCanceled && !taskCompletionSource.Task.IsCompleted)
                        {
                            taskCompletionSource.TrySetException(onTimeout((TState)state2!));
                        }
                    },
                    state: state,
                    cancellationToken: CancellationToken.None,
                    continuationOptions: TaskContinuationOptions.ExecuteSynchronously,
                    scheduler: TaskScheduler.Default);
        }

        internal static void WaitForCompletion(
            Task task,
            int timeoutInSeconds,
            Action? onTimeout = null,
            bool rethrowExceptions = true)
        {
            try
            {
                TimeSpan timeout = timeoutInSeconds > 0
                    ? TimeSpan.FromSeconds(timeoutInSeconds)
                    : Timeout.InfiniteTimeSpan;
                task.Wait(timeout);
            }
            catch (AggregateException ae)
            {
                if (rethrowExceptions)
                {
                    Debug.Assert(ae.InnerException is not null, "Inner exception is null");
                    Debug.Assert(ae.InnerExceptions.Count == 1, "There is more than one exception in AggregateException");
                    ExceptionDispatchInfo.Capture(ae.InnerException).Throw();
                }
            }

            if (!task.IsCompleted)
            {
                ObserveContinuationException(task);
                onTimeout?.Invoke();
            }
        }

        private static void ObserveContinuationException(Task continuationTask)
        {
            continuationTask.ContinueWith(
                static task =>
                {
                    SqlClientEventSource.Log.TryTraceEvent("Unobserved task exception: {0}", task.Exception);
                    _ = task.Exception;
                },
                CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously,
                TaskScheduler.Default);
        }

        private record ContinuationState(
            Action? OnCancellation,
            Action<Exception>? OnFailure,
            Action OnSuccess,
            TaskCompletionSource<object?> TaskCompletionSource);

        private record ContinuationState<TState>(
            Action<TState>? OnCancellation,
            Action<TState, Exception>? OnFailure,
            Action<TState> OnSuccess,
            TState State,
            TaskCompletionSource<object?> TaskCompletionSource)
            where TState : class;

        private record ContinuationState<TState1, TState2>(
            Action<TState1, TState2>? OnCancellation,
            Action<TState1, TState2, Exception>? OnFailure,
            Action<TState1, TState2> OnSuccess,
            TState1 State1,
            TState2 State2,
            TaskCompletionSource<object?> TaskCompletionSource)
            where TState1 : class
            where TState2 : class;
    }
}
