namespace Contellation.Custom.Controls
{
    public class FilterItemDate : FilterBase
    {
        public List<FilterItemDate> Children { get; set; } = null!;

        private bool? isChecked;
        /// <summary>
        /// State of checkbox
        /// </summary>
        public bool? IsChecked
        {
            get { return isChecked; }
            set { SetIsChecked(value, true, true); }
        }

        // Đổi tên trường private theo quy ước _camelCase (CODING_CONVENTIONS.md): initialState → _initialState. Chỉ là private nên không ảnh hưởng API.
        private bool? _initialState;
        /// <summary>
        /// Initial state
        /// </summary>
        public bool? Initialize
        {
            set
            {
                _initialState = value;
                isChecked = value;
            }
        }

        public FilterItem Item { get; set; } = null!;
        public FilterItemDate Parent { get; set; } = null!;
        public List<FilterItemDate> Tree { get; set; } = null!;

        private void SetIsChecked(bool? value, bool updateChildren, bool updateParent)
        {
            if (value == isChecked) return;

            isChecked = value;

            IsChanged = _initialState != isChecked;

            // filter Item linked to the day, it propagates the states changes.
            // Only the days have a reference to an item in the list used to generate the tree.
            if (Item != null)
            {
                Item.IsChanged = IsChanged;
                Item.Initialize = IsChecked == true;
            }

            // (Select All) item
            if (Level == 0) { Tree?.Skip(1).ToList().ForEach(c => { c.SetIsChecked(value, true, true); }); }

            // state.HasValue : !null
            if (updateChildren && isChecked.HasValue && Level > 0) { Children?.ForEach(c => { c.SetIsChecked(value, true, false); }); }

            if (updateParent) { Parent?.VerifyCheckedState(); }

            OnPropertyChanged(nameof(IsChecked));
        }

        private void VerifyCheckedState()
        {
            bool? b = null;

            for (var i = 0; i < Children.Count; ++i)
            {
                var item = Children[i];
                var current = item.IsChecked;

                if (i == 0)
                {
                    b = current;
                }
                else if (b != current)
                {
                    b = null;
                    break;
                }
            }

            SetIsChecked(b, false, true);
        }
    }
}
