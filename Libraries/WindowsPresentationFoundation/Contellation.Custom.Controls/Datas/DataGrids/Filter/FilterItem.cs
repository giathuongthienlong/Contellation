namespace Contellation.Custom.Controls
{
    public class FilterItem : FilterBase
    {
        private bool isChecked;
        /// <summary>
        /// State of checkbox
        /// </summary>
        public bool IsChecked
        {
            get { return isChecked; }
            set
            {
                isChecked = value;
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
                isChecked = value;
            }
        }
    }
}
