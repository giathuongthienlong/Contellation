namespace Contellation.Custom.Interactivities.Layouts
{
    public class AdornerContainer : System.Windows.Documents.Adorner
    {
        // Đổi tên trường private theo quy ước _camelCase (CODING_CONVENTIONS.md): child → _child. Chỉ là private nên không ảnh hưởng API.
        private UIElement _child;

        public AdornerContainer(UIElement adornedElement) : base(adornedElement) { }

        protected override Size ArrangeOverride(Size finalSize)
        {
            if (_child != null)
            {
                _child.Arrange(new Rect(finalSize));
            }

            return finalSize;
        }

        public UIElement Child
        {
            get { return _child; }
            set
            {
                this.AddVisualChild(value);
                _child = value;
            }
        }

        protected override int VisualChildrenCount { get { return _child == null ? 0 : 1; } }

        protected override Visual GetVisualChild(int index)
        {
            return index == 0 && _child != null ? _child : base.GetVisualChild(index);
        }
    }
}
