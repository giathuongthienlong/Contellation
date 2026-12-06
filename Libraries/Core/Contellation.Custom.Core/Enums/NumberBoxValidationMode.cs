namespace Contellation.Custom.Enums.Control
{
    /// <summary>
    /// Cách NumberBox xử lý khi người dùng nhập giá trị không hợp lệ.
    /// </summary>
    public enum NumberBoxValidationMode
    {
        /// <summary>
        /// Giá trị không hợp lệ bị ghi đè bằng giá trị hợp lệ gần nhất (mặc định).
        /// </summary>
        InvalidInputOverwritten,

        /// <summary>
        /// Tắt kiểm tra đầu vào.
        /// </summary>
        Disabled
    }
}
