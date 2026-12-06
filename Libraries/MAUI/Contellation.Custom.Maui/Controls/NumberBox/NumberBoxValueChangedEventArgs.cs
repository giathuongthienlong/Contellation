namespace Contellation.Custom.Maui.Controls
{
    /// <summary>
    /// Dữ liệu sự kiện <see cref="NumberBox.ValueChanged"/> (giá trị có thể <c>null</c> khi ô trống).
    /// </summary>
    public class NumberBoxValueChangedEventArgs : EventArgs
    {
        /// <summary>Tạo dữ liệu sự kiện.</summary>
        public NumberBoxValueChangedEventArgs(double? _oldValue, double? _newValue)
        {
            OldValue = _oldValue;
            NewValue = _newValue;
        }

        /// <summary>Giá trị cũ.</summary>
        public double? OldValue { get; }

        /// <summary>Giá trị mới (đã làm tròn và giới hạn).</summary>
        public double? NewValue { get; }
    }
}
