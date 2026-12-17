namespace Contellation.Custom.Enums.Control
{
    // Thêm mới (yêu cầu "Gravatars dễ dùng hơn"): chọn hình ảnh đại diện bằng một thuộc tính thay vì phải đổi Style
    // (GravatarCircle dùng OpacityMask) hoặc tự viết template.
    /// <summary>Hình dạng của ui:Gravatar.</summary>
    public enum GravatarShape
    {
        /// <summary>Vuông góc (mặc định, giống trước).</summary>
        Square,

        /// <summary>Vuông bo góc theo CornerRadius.</summary>
        Rounded,

        /// <summary>Tròn (bán kính = nửa cạnh ngắn).</summary>
        Circle
    }
}
