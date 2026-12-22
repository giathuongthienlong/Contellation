using Core.Data.ProviderBase;
using System.Diagnostics;

namespace Core.Data.SqlClient.ConnectionPool
{
    internal sealed class ConnectionPoolSlots
    {
        private sealed class Reservation<T> : IDisposable
        {
            private Action<T> cleanupCallback;
            private T state;
            private bool _retain = false;
            private bool _disposed = false;

            internal Reservation(T state, Action<T> cleanupCallback)
            {
                this.state = state;
                this.cleanupCallback = cleanupCallback;
            }

            public void Dispose()
            {
                if (_disposed)
                {
                    return;
                }

                _disposed = true;

                if (!_retain)
                {
                    cleanupCallback(state);
                }
            }

            internal void Keep()
            {
                _retain = true;
            }
        }

        internal delegate DbConnectionInternal? CreateCallback();
        internal delegate void CleanupCallback(DbConnectionInternal? connection);

        private readonly DbConnectionInternal?[] _connections;
        private readonly uint _capacity;
        private int _reservations;
        private int _connectionCount;

        internal ConnectionPoolSlots(uint fixedCapacity)
        {
            if (fixedCapacity > int.MaxValue)
            {
                throw new ArgumentOutOfRangeException(nameof(fixedCapacity), "Capacity must be less than or equal to Int32.MaxValue.");
            }

            if (fixedCapacity == 0)
            {
                throw new ArgumentOutOfRangeException(nameof(fixedCapacity), "Capacity must be greater than zero.");
            }

            _capacity = fixedCapacity;
            _reservations = 0;
            _connectionCount = 0;
            _connections = new DbConnectionInternal?[fixedCapacity];
        }

        internal int ReservationCount => Volatile.Read(ref _reservations);

        internal int ConnectionCount => Volatile.Read(ref _connectionCount);

        internal DbConnectionInternal? Add(
            CreateCallback createCallback,
            CleanupCallback cleanupCallback)
        {
            DbConnectionInternal? connection = null;
            try
            {
                using var reservation = TryReserve();
                if (reservation is null)
                {
                    return null;
                }

                connection = createCallback();

                if (connection is null)
                {
                    return null;
                }

                for (int i = 0; i < _capacity; i++)
                {
                    if (Interlocked.CompareExchange(ref _connections[i], connection, null) == null)
                    {
                        Interlocked.Increment(ref _connectionCount);
                        reservation.Keep();
                        return connection;
                    }
                }

                throw new InvalidOperationException(StringsHelper.GetString(Strings.SQL_ConnectionPoolNoEmptySlot));
            }
            catch
            {
                cleanupCallback(connection);
                throw;
            }
        }

        private void ReleaseReservation()
        {
            Interlocked.Decrement(ref _reservations);
            Debug.Assert(Volatile.Read(ref _reservations) >= 0, "Released a reservation that wasn't held");
        }

        internal bool TryRemove(DbConnectionInternal connection)
        {
            for (int i = 0; i < _connections.Length; i++)
            {
                if (Interlocked.CompareExchange(ref _connections[i], null, connection) == connection)
                {
                    Interlocked.Decrement(ref _connectionCount);
                    ReleaseReservation();
                    return true;
                }
            }

            return false;
        }

        internal bool TryReplace(DbConnectionInternal oldConnection, DbConnectionInternal newConnection)
        {
            for (int i = 0; i < _connections.Length; i++)
            {
                if (Interlocked.CompareExchange(ref _connections[i], newConnection, oldConnection) == oldConnection)
                {
                    return true;
                }
            }

            return false;
        }

        public Enumerator GetEnumerator() => new(_connections);

        internal struct Enumerator
        {
            private readonly DbConnectionInternal?[] _connections;
            private int _index;
            private DbConnectionInternal? _current;

            internal Enumerator(DbConnectionInternal?[] connections)
            {
                _connections = connections;
                _index = -1;
                _current = null;
            }

            public DbConnectionInternal Current => _current!;

            public bool MoveNext()
            {
                while (++_index < _connections.Length)
                {
                    DbConnectionInternal? connection = Volatile.Read(ref _connections[_index]);
                    if (connection is not null)
                    {
                        _current = connection;
                        return true;
                    }
                }

                _current = null;
                return false;
            }
        }

        private Reservation<ConnectionPoolSlots>? TryReserve()
        {
            for (var expected = Volatile.Read(ref _reservations); expected < _capacity; expected = Volatile.Read(ref _reservations))
            {
                if (Interlocked.CompareExchange(ref _reservations, expected + 1, expected) != expected)
                {
                    continue;
                }

                return new Reservation<ConnectionPoolSlots>(this, (slots) => slots.ReleaseReservation());
            }
            return null;
        }
    }
}
