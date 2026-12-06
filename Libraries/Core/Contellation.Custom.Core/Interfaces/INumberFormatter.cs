namespace Contellation.Custom.Interfaces.Control.Number
{
    /// <summary>
    /// Chuyển giá trị số thành chuỗi hiển thị, mỗi kiểu dữ liệu một hàm riêng.
    /// </summary>
    /// <remarks>
    /// Giữ tên cũ (tiền tố <c>I</c>) để không phá vỡ code đang dùng; interface mới trong thư viện dùng tiền tố <c>In_</c>.
    /// </remarks>
    public interface INumberFormatter
    {
        /// <summary>
        /// Chuỗi hiển thị của giá trị <see cref="double"/> (null → chuỗi rỗng).
        /// </summary>
        string FormatDouble(double? value);

        /// <summary>
        /// Chuỗi hiển thị của giá trị <see cref="int"/> (null → chuỗi rỗng).
        /// </summary>
        string FormatInt(int? value);

        /// <summary>
        /// Chuỗi hiển thị của giá trị <see cref="uint"/> (null → chuỗi rỗng).
        /// </summary>
        string FormatUInt(uint? value);
    }
}
