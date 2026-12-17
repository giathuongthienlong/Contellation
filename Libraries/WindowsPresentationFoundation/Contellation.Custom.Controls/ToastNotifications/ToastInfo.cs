using Contellation.Custom.Enums.Control;
using System.Windows.Input;
using System.Windows.Threading;

// Đổi namespace Contellation.Custom.Controls.ToastNotifications → Contellation.Custom.Controls:
// theo quy ước thư viện (CODING_CONVENTIONS.md) mọi kiểu public của control nằm chung namespace Contellation.Custom.Controls
// để dùng chung một xmlns "ui:" và một using; bản cũ còn thiếu using Enums.Control nên không biên dịch được (ToastType).
namespace Contellation.Custom.Controls
{
    /// <summary>Thông tin tạo một Toast (dùng cho Toast.Show / Success / Info / ... khi cần nhiều tuỳ chọn).</summary>
    public class ToastInfo
    {
        /// <summary>Nội dung thông báo.</summary>
        public string? Message { get; set; }

        // Thêm: tiêu đề in đậm phía trên nội dung (bỏ trống thì không hiển thị).
        /// <summary>Tiêu đề (tuỳ chọn).</summary>
        public string? Title { get; set; }

        public bool ShowDateTime { get; set; } = true;

        /// <summary>Thời gian tự đóng (giây). Bị <see cref="Duration"/> ghi đè nếu đặt.</summary>
        public int WaitTime { get; set; } = 6;

        // Thêm: thời gian tự đóng dạng TimeSpan (cho phép số lẻ giây, dễ đọc hơn WaitTime).
        /// <summary>Thời gian tự đóng; null = dùng <see cref="WaitTime"/>.</summary>
        public TimeSpan? Duration { get; set; }

        // Đổi giá trị mặc định "Cancel"/"Confirm" → tiếng Việt cho khớp ngôn ngữ của thư viện; vẫn đặt lại được.
        public string CancelStr { get; set; } = "Huỷ";

        public string ConfirmStr { get; set; } = "Đồng ý";

        public Func<bool, bool>? ActionBeforeClose { get; set; }

        // Đổi bool → bool?: null = theo loại (Error/Fatal/Ask giữ mở, còn lại tự đóng).
        // Trước đây Error/Fatal luôn bị ép StaysOpen = true trừ khi bật IsCustom → đặt StaysOpen = false không có tác dụng.
        public bool? StaysOpen { get; set; }

        // Giữ để tương thích: trước đây cần IsCustom = true thì IconKey/StaysOpen tự đặt mới được tôn trọng.
        // Nay mọi giá trị tự đặt đều được tôn trọng nên cờ này không còn tác dụng.
        [Obsolete("Không cần nữa: mọi giá trị đặt trong ToastInfo đều được tôn trọng. Sẽ bỏ ở phiên bản sau.")]
        public bool IsCustom { get; set; }

        public ToastType Type { get; set; }

        /// <summary>Icon dạng Geometry (tuỳ chọn). Nên dùng <see cref="IconKind"/>.</summary>
        public Geometry? Icon { get; set; }

        // Thêm: icon theo chuỗi Kind của Contellation.Icons (vd "fa:Bell") — quy ước icon của thư viện.
        /// <summary>Icon theo Kind (vd "fa:Bell"); null = icon mặc định theo <see cref="Type"/>.</summary>
        public string? IconKind { get; set; }

        /// <summary>Khoá tài nguyên Geometry dùng làm icon (tuỳ chọn).</summary>
        public string? IconKey { get; set; }

        public Brush? IconBrush { get; set; }

        /// <summary>Khoá tài nguyên Brush cho icon (tuỳ chọn).</summary>
        public string? IconBrushKey { get; set; }

        // Đổi bool → bool?: null = theo loại (Fatal/Ask không có nút đóng), xem StaysOpen.
        public bool? ShowCloseButton { get; set; }

        /// <summary>Token của panel host đã đăng ký (Toast.Token); trống = host mặc định của cửa sổ đang hoạt động.</summary>
        public string? Token { get; set; }

        // Thêm: vị trí cho host tự tạo (lớp phủ trong cửa sổ / cửa sổ toàn màn hình); null = Toast.DefaultPosition.
        public ToastPosition? Position { get; set; }

        // Thêm: nút hành động tuỳ chọn (vd "Hoàn tác"). Bấm → chạy Action/ActionCommand rồi đóng Toast.
        /// <summary>Chữ trên nút hành động; trống = không có nút.</summary>
        public string? ActionText { get; set; }

        public Action? Action { get; set; }

        public ICommand? ActionCommand { get; set; }

        public object? ActionCommandParameter { get; set; }

        public FlowDirection FlowDirection { get; set; }

        public Dispatcher? Dispatcher { get; set; }
    }
}
