using System.Reflection;

namespace Contellation.Custom.Events.Interactivity
{
    public sealed class EventObserver : IDisposable
    {
        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): eventInfo → _eventInfo, target → _target, handler → _handler. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private EventInfo _eventInfo;
        private object _target;
        private Delegate _handler;

        public EventObserver(EventInfo eventInfo, object target, Delegate handler)
        {
            if (eventInfo == null)
            {
                throw new ArgumentNullException(nameof(eventInfo));
            }

            if (handler == null)
            {
                throw new ArgumentNullException(nameof(handler));
            }

            _eventInfo = eventInfo;
            _target = target;
            _handler = handler;
            _eventInfo.AddEventHandler(_target, handler);
        }

        public void Dispose()
        {
            _eventInfo.RemoveEventHandler(_target, _handler);
        }
    }
}
