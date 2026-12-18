using Contellation.Custom.Enums.Control;

namespace Contellation.Custom.Interfaces.Control
{
    // Thêm: giao diện dịch vụ Toast cho MVVM — ViewModel nhận In_ToastService qua constructor (DI) thay vì gọi
    // thẳng lớp tĩnh Toast, nhờ vậy test ViewModel được bằng bản giả (mock) mà không cần UI.
    // Bản cài đặt mặc định: Contellation.Custom.Controls.ToastService.
    public interface In_ToastService
    {
        /// <summary>Hiện một Toast. token rỗng = host mặc định của cửa sổ đang hoạt động.</summary>
        void Show(string message, ToastType type = ToastType.Info, string? title = null, TimeSpan? duration = null, string? token = null);

        void Success(string message, string? title = null);

        void Info(string message, string? title = null);

        void Warning(string message, string? title = null);

        void Error(string message, string? title = null);

        /// <summary>Toast hỏi Đồng ý/Huỷ; callback nhận true khi đồng ý, trả false để giữ Toast mở.</summary>
        void Ask(string message, Func<bool, bool> callback, string? title = null);

        /// <summary>Đóng mọi Toast của host (token rỗng = host mặc định).</summary>
        void Clear(string? token = null);
    }
}
