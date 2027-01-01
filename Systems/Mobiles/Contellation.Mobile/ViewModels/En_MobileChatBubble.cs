// Thêm mới: Lớp trình bày bong bóng tin nhắn nội bộ trên Mobile (tách riêng 1 lớp/file theo chuẩn Contellation).
namespace Contellation.Mobile.ViewModels
{
    /// <summary>
    /// Mô hình hiển thị một tin nhắn trong cửa sổ hội thoại Mobile.
    /// </summary>
    public sealed class En_MobileChatBubble
    {
        public long MessageId { get; set; }
        public string SenderEmployeeId { get; set; } = string.Empty;
        public string SenderName { get; set; } = string.Empty;
        public string Content { get; set; } = string.Empty;
        public DateTime SentAt { get; set; }
        public bool IsMine { get; set; }

        public string TimeText => SentAt.ToString("HH:mm dd/MM");
        public LayoutOptions BubbleAlignment => IsMine ? LayoutOptions.End : LayoutOptions.Start;
    }
}
