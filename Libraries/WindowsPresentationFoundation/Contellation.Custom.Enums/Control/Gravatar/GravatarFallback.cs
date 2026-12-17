namespace Contellation.Custom.Enums.Control
{
    // Thêm mới (yêu cầu "Gravatars dễ dùng hơn"): hiện gì khi chưa/không có ảnh (không có Source, email không có Gravatar,
    // mất mạng hoặc đang tải).
    /// <summary>Nội dung thay thế khi ui:Gravatar không có ảnh.</summary>
    public enum GravatarFallback
    {
        /// <summary>Hoạ tiết identicon sinh từ Id/Email (mặc định, giống trước).</summary>
        Identicon,

        /// <summary>Chữ viết tắt (Initials hoặc lấy từ DisplayName/Email) trên nền màu theo mã băm.</summary>
        Initials,

        /// <summary>Không hiện gì ngoài nền.</summary>
        None
    }
}
