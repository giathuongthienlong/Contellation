// Thêm mới: Thực thể mục chọn phân hệ (HRM / CRM) hỗ trợ thông báo thay đổi trạng thái chọn cho WPF binding.
using Contellation.General;
using Systems.Interfaces;

namespace Systems.ViewModels.Models
{
    /// <summary>
    /// Tùy chọn phân hệ truy cập hiển thị trên màn hình 01.1 và thanh bên 01.2.
    /// </summary>
    public sealed class En_ModuleOption : OnChanged, In_ModuleOption
    {
        private string _moduleCode = string.Empty;
        private string _displayName = string.Empty;
        private string _shortName = string.Empty;
        private string _statusText = "Đã cấp quyền ✓";
        private bool _isAllowed = true;
        private bool _isSelected;

        public string ModuleCode
        {
            get => _moduleCode;
            set => SetProperty(ref _moduleCode, value);
        }

        public string DisplayName
        {
            get => _displayName;
            set => SetProperty(ref _displayName, value);
        }

        public string ShortName
        {
            get => _shortName;
            set => SetProperty(ref _shortName, value);
        }

        public string StatusText
        {
            get => _statusText;
            set => SetProperty(ref _statusText, value);
        }

        public bool IsAllowed
        {
            get => _isAllowed;
            set => SetProperty(ref _isAllowed, value);
        }

        public bool IsSelected
        {
            get => _isSelected;
            set => SetProperty(ref _isSelected, value);
        }
    }
}
