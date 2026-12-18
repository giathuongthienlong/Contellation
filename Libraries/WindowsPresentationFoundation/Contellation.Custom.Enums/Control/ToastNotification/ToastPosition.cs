namespace Contellation.Custom.Enums.Control
{
    // Thêm: vị trí hiển thị Toast cho host tự tạo (lớp phủ trong cửa sổ và cửa sổ toàn màn hình).
    // Trước đây vị trí bị cố định ở góc trên-phải; enum này cho phép chọn góc/giữa mà không phải tự dựng panel.
    public enum ToastPosition
    {
        TopRight,
        TopLeft,
        TopCenter,
        BottomRight,
        BottomLeft,
        BottomCenter
    }
}
