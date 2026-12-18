namespace Contellation.Custom.Enums.Control.Boxes
{
    /// <summary>Cách <c>ui:CheckComboBox</c> hiển thị các mục đã chọn trong ô.</summary>
    public enum CheckComboBoxDisplayMode
    {
        /// <summary>Chuỗi nối bằng dấu phân cách, ví dụ "Hà Nội, Huế, Đà Nẵng".</summary>
        Text,

        /// <summary>Mỗi mục là một "chip" có nút xóa (x).</summary>
        Chips,

        /// <summary>Chỉ hiện số lượng, ví dụ "3 mục đã chọn".</summary>
        Count,
    }
}
