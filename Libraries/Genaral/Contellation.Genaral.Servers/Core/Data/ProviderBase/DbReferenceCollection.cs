using System.Diagnostics;

#if NETFRAMEWORK
using System.Runtime.ConstrainedExecution;
using System.Security.Permissions;
#endif

namespace Core.Data.ProviderBase
{
    internal abstract class DbReferenceCollection
    {
        #region Constants
        private const int LockPollTime = 100;

        private const int DefaultCollectionSize = 20;
        #endregion

        #region Fields
        private CollectionEntry[] _items;

        private readonly object _itemLock;

        private int _estimatedCount;

        private int _lastItemIndex;

        private volatile bool _isNotifying;
        #endregion

        private struct CollectionEntry
        {
            private int _refInfo;
            private WeakReference<object> _weakReference;

            public void SetNewTarget(int refInfo, object target)
            {
                Debug.Assert(!TryGetTarget(out _), "Entry already has a valid target");
                Debug.Assert(refInfo != 0, "Bad reference info");
                Debug.Assert(target != null, "Invalid target");

                if (_weakReference == null)
                {
                    _weakReference = new WeakReference<object>(target, false);
                }
                else
                {
                    _weakReference.SetTarget(target);
                }
                _refInfo = refInfo;
            }

            public void RemoveTarget()
            {
                _refInfo = 0;
                _weakReference.SetTarget(null);
            }

            public readonly int RefInfo => _refInfo;

            public readonly bool TryGetTarget(out object target)
            {
                target = null;
                return _refInfo != 0 && _weakReference.TryGetTarget(out target);
            }
        }

        protected DbReferenceCollection()
        {
            _items = new CollectionEntry[DefaultCollectionSize];
            _itemLock = new object();
            _estimatedCount = 0;
            _lastItemIndex = 0;
        }

        public abstract void Add(object value, int refInfo);

        protected void AddItem(object value, int refInfo)
        {
            Debug.Assert(value != null && 0 != refInfo, "AddItem with null value or 0 reference info");
            bool itemAdded = false;

            lock (_itemLock)
            {
                for (int i = 0; i <= _lastItemIndex; ++i)
                {
                    if (_items[i].RefInfo == 0)
                    {
                        _items[i].SetNewTarget(refInfo, value);
                        Debug.Assert(_items[i].TryGetTarget(out _), "missing expected target");
                        itemAdded = true;
                        break;
                    }
                }

                if ((!itemAdded) && (_lastItemIndex + 1 < _items.Length))
                {
                    _lastItemIndex++;
                    _items[_lastItemIndex].SetNewTarget(refInfo, value);
                    itemAdded = true;
                }

                if (!itemAdded)
                {
                    for (int i = 0; i <= _lastItemIndex; ++i)
                    {
                        if (!_items[i].TryGetTarget(out _))
                        {
                            _items[i].SetNewTarget(refInfo, value);
                            Debug.Assert(_items[i].TryGetTarget(out _), "missing expected target");
                            itemAdded = true;
                            break;
                        }
                    }
                }

                if (!itemAdded)
                {
                    Array.Resize<CollectionEntry>(ref _items, _items.Length * 2);
                    _lastItemIndex++;
                    _items[_lastItemIndex].SetNewTarget(refInfo, value);
                }

                _estimatedCount++;
            }
        }

        internal T FindItem<T>(int refInfo, Func<T, bool> filterMethod) where T : class
        {
            bool lockObtained = false;
            try
            {
                TryEnterItemLock(ref lockObtained);
                if (lockObtained)
                {
                    if (_estimatedCount > 0)
                    {
                        for (int counter = 0; counter <= _lastItemIndex; counter++)
                        {
                            if (_items[counter].RefInfo == refInfo)
                            {
                                if (_items[counter].TryGetTarget(out object value))
                                {
                                    if (value is T tempItem && filterMethod(tempItem))
                                    {
                                        return tempItem;
                                    }
                                }
                            }
                        }
                    }
                }
            }
            finally
            {
                ExitItemLockIfNeeded(lockObtained);
            }

            return null;
        }

        public void Deactivate()
        {
            bool lockObtained = false;
            try
            {
                TryEnterItemLock(ref lockObtained);
                if (lockObtained)
                {
                    try
                    {
                        _isNotifying = true;

                        if (_estimatedCount > 0)
                        {
                            for (int index = 0; index <= _lastItemIndex; ++index)
                            {
                                if (_items[index].TryGetTarget(out object value))
                                {
                                    NotifyItem(_items[index].RefInfo, value);
                                    _items[index].RemoveTarget();
                                }
                                Debug.Assert(!_items[index].TryGetTarget(out _), "Unexpected target after notifying");
                            }
                            _estimatedCount = 0;
                        }

                        if (_items.Length > 100)
                        {
                            _lastItemIndex = 0;
                            _items = new CollectionEntry[DefaultCollectionSize];
                        }
                    }
                    finally
                    {
                        _isNotifying = false;
                    }
                }
            }
            finally
            {
                ExitItemLockIfNeeded(lockObtained);
            }
        }

        protected abstract void NotifyItem(int refInfo, object value);

        public abstract void Remove(object value);

        protected void RemoveItem(object value)
        {
            Debug.Assert(value != null, "RemoveItem with null");

            bool lockObtained = false;
            try
            {
                TryEnterItemLock(ref lockObtained);

                if (lockObtained)
                {
                    if (_estimatedCount > 0)
                    {
                        for (int index = 0; index <= _lastItemIndex; ++index)
                        {
                            if (_items[index].TryGetTarget(out object target) && value == target)
                            {
                                _items[index].RemoveTarget();
                                _estimatedCount--;
                                break;
                            }
                        }
                    }
                }
            }
            finally
            {
                ExitItemLockIfNeeded(lockObtained);
            }
        }

        private void TryEnterItemLock(ref bool lockObtained)
        {
            lockObtained = false;
            while ((!_isNotifying) && (!lockObtained))
            {
                Monitor.TryEnter(_itemLock, LockPollTime, ref lockObtained);
            }
        }

        private void ExitItemLockIfNeeded(bool lockObtained)
        {
            if (lockObtained)
            {
                Monitor.Exit(_itemLock);
            }
        }
    }
}
