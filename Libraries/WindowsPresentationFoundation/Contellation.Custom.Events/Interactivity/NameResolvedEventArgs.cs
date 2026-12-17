namespace Contellation.Custom.Events.Interactivity
{
    internal sealed class NameResolvedEventArgs : EventArgs
    {
        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): oldObject → _oldObject. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private object _oldObject;
        public object OldObject { get { return _oldObject; } }

        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): newObject → _newObject. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private object _newObject;
        public object NewObject { get { return _newObject; } }

        public NameResolvedEventArgs(object oldObject, object newObject)
        {
            _oldObject = oldObject;
            _newObject = newObject;
        }
    }
}
