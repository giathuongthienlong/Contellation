using Contellation.Custom.Enums.Control;
using Contellation.Custom.Interfaces.Control;

namespace Contellation.Custom.Controls
{
    // Thêm: cài đặt mặc định của In_ToastService (gọi lớp tĩnh Toast) để dùng trong MVVM/DI.
    // UseGlobal = true → hiện trên cửa sổ toàn màn hình (kể cả khi ứng dụng thu nhỏ); Token → host panel đã đăng ký.
    /// <summary>Dịch vụ Toast cho MVVM: đăng ký <c>services.AddSingleton&lt;In_ToastService, ToastService&gt;()</c>.</summary>
    public class ToastService : In_ToastService
    {
        /// <summary>Bản dùng chung khi không dùng DI.</summary>
        public static ToastService Default { get; } = new();

        /// <summary>true = hiện ở mức màn hình (cửa sổ Toast riêng, trên cùng).</summary>
        public bool UseGlobal { get; set; }

        /// <summary>Token host mặc định cho mọi lần gọi (null = host tự tạo trong cửa sổ đang hoạt động).</summary>
        public string? Token { get; set; }

        /// <summary>Vị trí cho host tự tạo; null = Toast.DefaultPosition.</summary>
        public ToastPosition? Position { get; set; }

        public void Show(string message, ToastType type = ToastType.Info, string? title = null, TimeSpan? duration = null, string? token = null)
            => Dispatch(new ToastInfo { Message = message, Title = title, Type = type, Duration = duration, Token = token ?? Token, Position = Position });

        public void Success(string message, string? title = null) => Show(message, ToastType.Success, title);

        public void Info(string message, string? title = null) => Show(message, ToastType.Info, title);

        public void Warning(string message, string? title = null) => Show(message, ToastType.Warning, title);

        public void Error(string message, string? title = null) => Show(message, ToastType.Error, title);

        public void Ask(string message, Func<bool, bool> callback, string? title = null)
            => Dispatch(new ToastInfo { Message = message, Title = title, Type = ToastType.Ask, ActionBeforeClose = callback, Token = Token, Position = Position });

        public void Clear(string? token = null)
        {
            // Xoá cả host toàn màn hình khi dịch vụ đang ở chế độ global, để Clear() khớp với nơi Show() đã hiện.
            if (UseGlobal) { Toast.ClearGlobal(); return; }
            Toast.Clear(token ?? Token ?? string.Empty);
        }

        // Một chỗ quyết định hiện trong cửa sổ hay toàn màn hình, tránh lặp ở từng phương thức.
        private void Dispatch(ToastInfo info)
        {
            if (UseGlobal) { Toast.ShowGlobal(info); }
            else { Toast.Show(info); }
        }
    }
}
