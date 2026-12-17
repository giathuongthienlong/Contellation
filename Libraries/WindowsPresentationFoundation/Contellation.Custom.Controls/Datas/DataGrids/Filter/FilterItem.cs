namespace Contellation.Custom.Controls
{
    public class FilterItem : FilterBase
    {
        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): isChecked → _isChecked. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private bool _isChecked;
        /// <summary>
        /// State of checkbox
        /// </summary>
        public bool IsChecked
        {
            get { return _isChecked; }
            set
            {
                _isChecked = value;
                IsChanged = value != _initialState;
                OnPropertyChanged(nameof(IsChecked));
            }
        }

        // Đổi tên trường private theo quy ước _camelCase (CODING_CONVENTIONS.md): initialState → _initialState. Chỉ là private nên không ảnh hưởng API.
        private bool _initialState;
        /// <summary>
        /// Initial state
        /// </summary>
        public bool Initialize
        {
            set
            {
                _initialState = value;
                _isChecked = value;
            }
        }
    }
}
