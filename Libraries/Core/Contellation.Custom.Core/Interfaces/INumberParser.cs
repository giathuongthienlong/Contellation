namespace Contellation.Custom.Interfaces.Control.Number
{
    /// <summary>
    /// Đọc giá trị số từ chuỗi.
    /// </summary>
    /// <remarks>
    /// Giữ tên cũ (tiền tố <c>I</c>) để không phá vỡ code đang dùng.
    /// </remarks>
    public interface INumberParser
    {
        /// <summary>
        /// Đọc <see cref="double"/>; trả về null nếu không đọc được.
        /// </summary>
        double? ParseDouble(string value);

        /// <summary>
        /// Đọc <see cref="int"/>; trả về null nếu không đọc được.
        /// </summary>
        int? ParseInt(string value);

        /// <summary>
        /// Đọc <see cref="uint"/>; trả về null nếu không đọc được.
        /// </summary>
        uint? ParseUInt(string value);
    }
}
