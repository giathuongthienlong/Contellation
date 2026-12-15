using System.Windows.Controls;
using System.Windows.Controls.Primitives;

namespace Contellation.Custom.Controls
{
    /// <summary>
    /// Represents a button with two parts that can be invoked separately. One part behaves like a standard button and the other part invokes a flyout.
    /// </summary>
    [TemplatePart(Name = TemplateElementToggleButton, Type = typeof(ToggleButton))]
    public class SplitButton : Button
    {
        /// <summary>
        /// Template element represented by the <c>ToggleButton</c> name.
        /// </summary>
        private const string TemplateElementToggleButton = "PART_ToggleButton";

        private ContextMenu? _contextMenu;

        /// <summary>
        /// Gets or sets control responsible for toggling the drop-down button.
        /// </summary>
        protected ToggleButton SplitButtonToggleButton { get; set; } = null!;

        /// <summary>
        /// Gets or sets the flyout associated with this button.
        /// </summary>
        public object? Flyout
        {
            get { return GetValue(FlyoutProperty); }
            set { SetValue(FlyoutProperty, value); }
        }
        public static readonly DependencyProperty FlyoutProperty = DependencyProperty.Register(nameof(Flyout), typeof(object),
            typeof(SplitButton), new PropertyMetadata(null, OnFlyoutChanged));

        private static void OnFlyoutChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is SplitButton dropDownButton) { dropDownButton.OnFlyoutChanged(e.NewValue); }
        }
        /// <summary>This method is invoked when the <see cref="FlyoutProperty"/> changes.</summary>
        /// <param name="value">The new value of <see cref="FlyoutProperty"/>.</param>
        protected virtual void OnFlyoutChanged(object value)
        {
            // Sửa: gỡ handler của menu cũ khi đổi Flyout (trước đây menu cũ vẫn giữ handler → rò rỉ và đổi IsDropDownOpen sai).
            if (_contextMenu is not null)
            {
                _contextMenu.Opened -= OnContextMenuOpened;
                _contextMenu.Closed -= OnContextMenuClosed;
                _contextMenu = null;
            }

            if (value is ContextMenu contextMenu)
            {
                _contextMenu = contextMenu;
                _contextMenu.Opened += OnContextMenuOpened;
                _contextMenu.Closed += OnContextMenuClosed;
            }
        }

        /// <summary>
        /// Gets or sets a value indicating whether the drop-down for a button is currently open.
        /// </summary>
        /// <returns>
        /// <see langword="true" /> if the drop-down is open; otherwise, <see langword="false" />. The default is <see langword="false" />.</returns>
        public bool IsDropDownOpen
        {
            get { return (bool)GetValue(IsDropDownOpenProperty); }
            set { SetValue(IsDropDownOpenProperty, value); }
        }
        public static readonly DependencyProperty IsDropDownOpenProperty = DependencyProperty.Register(nameof(IsDropDownOpen), typeof(bool),
            typeof(SplitButton), new PropertyMetadata(false, OnIsDropDownOpenChanged));
        private static void OnIsDropDownOpenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is SplitButton dropDownButton)
            {
                dropDownButton.OnIsDropDownOpenChanged(e.NewValue is bool boolVal && boolVal);
            }
        }

        /// <summary>
        /// This method is invoked when the <see cref="IsDropDownOpenProperty"/> changes.
        /// </summary>
        /// <param name="currentValue">The new value of <see cref="IsDropDownOpenProperty"/>.</param>
        protected virtual void OnIsDropDownOpenChanged(bool currentValue) { }

        // Dùng style mặc định riêng của SplitButton (thiếu DefaultStyleKey thì theme chỉ áp style của ui:Button, không có nút mũi tên).
        static SplitButton()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(SplitButton), new FrameworkPropertyMetadata(typeof(SplitButton)));
        }

        public SplitButton()
        {
            Unloaded += static (sender, _) =>
            {
                var self = (SplitButton)sender;

                self.ReleaseTemplateResources();
            };

            // Sửa: trước đây Unloaded gỡ handler Click nhưng không gắn lại khi control được nạp lại (đổi tab, ẩn/hiện) → nút mũi tên không mở menu nữa.
            Loaded += static (sender, _) =>
            {
                var self = (SplitButton)sender;
                if (self.SplitButtonToggleButton is null) { return; }

                self.SplitButtonToggleButton.Click -= self.OnSplitButtonToggleButtonOnClick;
                self.SplitButtonToggleButton.Click += self.OnSplitButtonToggleButtonOnClick;
            };
        }

        protected virtual void OnContextMenuClosed(object sender, RoutedEventArgs e)
        {
            SetCurrentValue(IsDropDownOpenProperty, false);
        }

        protected virtual void OnContextMenuOpened(object sender, RoutedEventArgs e)
        {
            SetCurrentValue(IsDropDownOpenProperty, true);
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            if (GetTemplateChild(TemplateElementToggleButton) is ToggleButton toggleButton)
            {
                SplitButtonToggleButton = toggleButton;

                SplitButtonToggleButton.Click -= OnSplitButtonToggleButtonOnClick;
                SplitButtonToggleButton.Click += OnSplitButtonToggleButtonOnClick;
            }
            else
            {
                throw new NullReferenceException($"Element {nameof(TemplateElementToggleButton)} of type {typeof(ToggleButton)} not found in {typeof(SplitButton)}");
            }
        }

        /// <summary>
        /// Triggered when the control is unloaded. Releases resource bindings.
        /// </summary>
        // Sửa: kiểm tra null — Unloaded có thể xảy ra trước khi template được áp (NullReferenceException).
        protected virtual void ReleaseTemplateResources()
        {
            if (SplitButtonToggleButton is not null) { SplitButtonToggleButton.Click -= OnSplitButtonToggleButtonOnClick; }
        }

        private void OnSplitButtonToggleButtonOnClick(object sender, RoutedEventArgs e)
        {
            if (sender is not ToggleButton || _contextMenu is null) { return; }

            _contextMenu.SetCurrentValue(MinWidthProperty, ActualWidth);
            _contextMenu.SetCurrentValue(ContextMenu.PlacementTargetProperty, this);
            _contextMenu.SetCurrentValue(ContextMenu.PlacementProperty, PlacementMode.Bottom);
            _contextMenu.SetCurrentValue(ContextMenu.IsOpenProperty, true);
        }
    }
}
