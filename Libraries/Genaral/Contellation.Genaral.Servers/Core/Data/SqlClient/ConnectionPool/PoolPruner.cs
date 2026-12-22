using Core.Data.Common;

namespace Core.Data.SqlClient.ConnectionPool
{
    internal sealed class PoolPruner : IDisposable
    {
        internal const int MaxSampleSize = 300;

        internal const int MinIntervalSeconds = 10;

        internal const int MaxIntervalSeconds = 24 * 60 * 60;

        private readonly ChannelDbConnectionPool _pool;

        private readonly Timer _timer;

        private readonly TimeSpan _samplingInterval;

        private readonly int _sampleSize;

        private readonly int[] _samples;

        private readonly int _medianIndex;

        private volatile bool _timerEnabled;

        private int _sampleIndex;

        internal PoolPruner(ChannelDbConnectionPool pool, TimeSpan idleTimeout)
        {
            _pool = pool;

            int idleTimeoutSeconds = Math.Max(1, (int)idleTimeout.TotalSeconds);

            int intervalForMaxSamples = DivideRoundingUp(idleTimeoutSeconds, MaxSampleSize);
            int flooredInterval = Math.Max(intervalForMaxSamples, MinIntervalSeconds);
            int intervalSeconds = Math.Min(flooredInterval, MaxIntervalSeconds);

            int sampleSize = Math.Min(MaxSampleSize, DivideRoundingUp(idleTimeoutSeconds, intervalSeconds));

            if (intervalSeconds != MinIntervalSeconds)
            {
                SqlClientEventSource.Log.TryPoolerTraceEvent(
                    "PoolPruner.PoolPruner | INFO | Idle timeout {0}s derived a pruning interval of {1}s with {2} samples (max {3}).",
                    idleTimeoutSeconds, intervalSeconds, sampleSize, MaxSampleSize);
            }

            _samplingInterval = TimeSpan.FromSeconds(intervalSeconds);
            _sampleSize = sampleSize;

            _medianIndex = DivideRoundingUp(_sampleSize, 2) - 1;
            _samples = new int[_sampleSize];

            _timer = ADP.UnsafeCreateTimer(OnPruningCallback, null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
        }

        #region Internal test surface

        internal bool IsTimerEnabled => _timerEnabled;

        internal int SampleIndex => _sampleIndex;

        internal int SampleSize => _sampleSize;

        internal TimeSpan SamplingInterval => _samplingInterval;

        internal ReadOnlySpan<int> Samples => _samples;

        #endregion

        internal void UpdateTimer()
        {
            if (!_pool.IsRunning)
            {
                return;
            }

            lock (_timer)
            {
                if (!_pool.IsRunning)
                {
                    return;
                }

                int numConnections = _pool.Count;

                if (numConnections > _pool.PoolGroupOptions.MinPoolSize && !_timerEnabled)
                {
                    _timerEnabled = true;
                    _timer.Change(_samplingInterval, Timeout.InfiniteTimeSpan);
                }
                else if (numConnections <= _pool.PoolGroupOptions.MinPoolSize && _timerEnabled)
                {
                    _timer.Change(Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
                    _sampleIndex = 0;
                    _timerEnabled = false;
                }
            }
        }

        internal void OnPruningCallback(object? state)
        {
            int toPrune;

            lock (_timer)
            {
                if (!_timerEnabled)
                {
                    return;
                }

                _samples[_sampleIndex] = _pool.IdleCount;

                if (_sampleIndex != _sampleSize - 1)
                {
                    _sampleIndex++;
                    _timer.Change(_samplingInterval, Timeout.InfiniteTimeSpan);
                    return;
                }

                Array.Sort(_samples);
                toPrune = _samples[_medianIndex];
                _sampleIndex = 0;
                _timer.Change(_samplingInterval, Timeout.InfiniteTimeSpan);
            }

            _pool.PruneConnections(toPrune);
        }

        public void Dispose()
        {
            lock (_timer)
            {
                _timerEnabled = false;
                _timer.Dispose();
            }
        }

        internal static int DivideRoundingUp(int value, int divisor) => 1 + (value - 1) / divisor;
    }
}
