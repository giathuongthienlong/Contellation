// Thêm mới: Mô tả siêu dữ liệu và trạng thái của một Shared Project Contellation.Genaral trong registry phân luồng gói.
namespace Contellation.Genaral.Modules
{
    /// <summary>
    /// Mô tả một Shared Project Contellation.Genaral như một gói có thể mở/đóng theo nền tảng.
    /// </summary>
    public sealed class SharedPackageDescriptor
    {
        private readonly Func<object?>? _initializer;
        private readonly Action? _cleanup;
        private object? _instance;

        /// <summary>Id duy nhất của gói (thường trùng tên Shared Project).</summary>
        public string Id { get; }

        /// <summary>Tên hiển thị ngắn gọn.</summary>
        public string Name { get; }

        /// <summary>Mô tả tiếng Việt về vai trò của gói.</summary>
        public string Description { get; }

        /// <summary>Danh sách Id các gói phụ thuộc bắt buộc phải mở trước.</summary>
        public IReadOnlyList<string> Dependencies { get; }

        /// <summary>Các nền tảng được khuyến nghị dùng gói này.</summary>
        public IReadOnlyList<AppPlatform> SupportedPlatforms { get; }

        /// <summary><c>true</c> nếu gói đang được đánh dấu mở ở runtime.</summary>
        public bool IsLoaded { get; private set; }

        /// <summary>Đối tượng khởi tạo tùy chọn trả về từ Factory (có thể <c>null</c>).</summary>
        public object? Instance => _instance;

        /// <summary>Khởi tạo mô tả gói Shared Project.</summary>
        public SharedPackageDescriptor(
            string id,
            string name,
            string description,
            IEnumerable<string>? dependencies = null,
            IEnumerable<AppPlatform>? supportedPlatforms = null,
            Func<object?>? initializer = null,
            Action? cleanup = null)
        {
            Id = id ?? throw new ArgumentNullException(nameof(id));
            Name = name ?? id;
            Description = description ?? string.Empty;
            Dependencies = dependencies?.ToArray() ?? Array.Empty<string>();
            SupportedPlatforms = supportedPlatforms?.ToArray() ?? new[] { AppPlatform.All };
            _initializer = initializer;
            _cleanup = cleanup;
        }

        /// <summary>Đánh dấu gói đã mở và gọi Factory nếu có.</summary>
        internal void MarkOpened()
        {
            if (IsLoaded)
                return;

            _instance = _initializer?.Invoke();
            IsLoaded = true;
        }

        /// <summary>Đánh dấu gói đã đóng và gọi cleanup nếu có.</summary>
        internal void MarkClosed()
        {
            if (!IsLoaded)
                return;

            try
            {
                _cleanup?.Invoke();
                if (_instance is IDisposable disposable)
                    disposable.Dispose();
            }
            finally
            {
                _instance = null;
                IsLoaded = false;
            }
        }
    }
}
