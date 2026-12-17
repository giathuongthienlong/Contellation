using Contellation.Custom.Helpers;
using Contellation.Custom.Interactivities.Layouts;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;

namespace Contellation.Custom.Controls
{
    [TemplatePart(Name = BackElement, Type = typeof(Border))]
    public class Dialog : ContentControl
    {
        /// <summary>
        /// Dùng style mặc định của chính <see cref="Dialog"/> (Themes/Generic.xaml) thay vì style của lớp cha.
        /// </summary>
        static Dialog()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(Dialog), new FrameworkPropertyMetadata(typeof(Dialog)));
        }

        private const string BackElement = "PART_BackElement";

        private string _token = null!;
        private Border _backElement = null!;
        private AdornerContainer _container = null!;

        // Đổi tên (CODING_CONVENTIONS: trường private dùng _camelCase): ContainerDict → _containerDict, DialogDict → _dialogDict. Chỉ đổi tên nội bộ, cập nhật mọi chỗ dùng; API công khai không đổi.
        private static readonly Dictionary<string, FrameworkElement> _containerDict = new();
        private static readonly Dictionary<string, Dialog> _dialogDict = new();

        public static readonly DependencyProperty IsClosedProperty = DependencyProperty.Register(
            nameof(IsClosed), typeof(bool), typeof(Dialog), new PropertyMetadata(false));

        public bool IsClosed
        {
            get => (bool)GetValue(IsClosedProperty);
            internal set => SetValue(IsClosedProperty, value);
        }

        public static readonly DependencyProperty MaskCanCloseProperty = DependencyProperty.RegisterAttached(
            "MaskCanClose", typeof(bool), typeof(Dialog), new FrameworkPropertyMetadata(false, FrameworkPropertyMetadataOptions.Inherits));

        public static void SetMaskCanClose(DependencyObject element, bool value)
            => element.SetValue(MaskCanCloseProperty, value);

        public static bool GetMaskCanClose(DependencyObject element)
            => (bool)element.GetValue(MaskCanCloseProperty);

        public static readonly DependencyProperty MaskBrushProperty = DependencyProperty.Register(
            nameof(MaskBrush), typeof(Brush), typeof(Dialog), new PropertyMetadata(default(Brush)));

        public Brush MaskBrush
        {
            get => (Brush)GetValue(MaskBrushProperty);
            set => SetValue(MaskBrushProperty, value);
        }

        public static readonly DependencyProperty TokenProperty = DependencyProperty.RegisterAttached(
            "Token", typeof(string), typeof(Dialog), new PropertyMetadata(default(string), OnTokenChanged));

        private static void OnTokenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is FrameworkElement element)
            {
                if (e.NewValue == null)
                {
                    Unregister(element);
                }
                else
                {
                    Register(e.NewValue.ToString(), element);
                }
            }
        }

        public static void SetToken(DependencyObject element, string value)
            => element.SetValue(TokenProperty, value);

        public static string GetToken(DependencyObject element)
            => (string)element.GetValue(TokenProperty);

        public Dialog()
        {
            //CommandBindings.Add(new CommandBinding(ControlCommands.Close, (s, e) => Close()));
        }

        public static void Register(string token, FrameworkElement element)
        {
            if (string.IsNullOrEmpty(token) || element == null) return;
            _containerDict[token] = element;
        }

        public static void Unregister(string token, FrameworkElement element)
        {
            if (string.IsNullOrEmpty(token) || element == null) return;

            if (_containerDict.ContainsKey(token))
            {
                if (ReferenceEquals(_containerDict[token], element))
                {
                    _containerDict.Remove(token);
                }
            }
        }

        public static void Unregister(FrameworkElement element)
        {
            if (element == null) return;
            var first = _containerDict.FirstOrDefault(item => ReferenceEquals(element, item.Value));
            if (!string.IsNullOrEmpty(first.Key))
            {
                _containerDict.Remove(first.Key);
            }
        }

        public static void Unregister(string token)
        {
            if (string.IsNullOrEmpty(token)) return;

            if (_containerDict.ContainsKey(token))
            {
                _containerDict.Remove(token);
            }
        }

        public static Dialog Show<T>(string token = "") where T : new() => Show(new T(), token);

        public static Dialog Show(object content, string token = "")
        {
            var dialog = new Dialog
            {
                _token = token,
                Content = content
            };

            FrameworkElement element;
            AdornerDecorator decorator;

            if (string.IsNullOrEmpty(token))
            {
                element = WindowHelper.GetActiveWindow();
                decorator = VisualHelper.GetChild<AdornerDecorator>(element);
            }
            else
            {
                Close(token);
                _dialogDict[token] = dialog;
                // Sửa (rà soát controls): token chưa Register → element null → GetChild(null) lỗi. Nay rơi về cửa sổ đang active (giống Toast).
                if (!_containerDict.TryGetValue(token, out element!) || element == null) { element = WindowHelper.GetActiveWindow(); }
                decorator = element is Window ?
                    VisualHelper.GetChild<AdornerDecorator>(element) :
                    VisualHelper.GetChild<DialogContainer>(element);
            }

            if (decorator != null)
            {
                if (decorator.Child != null)
                {
                    decorator.Child.IsEnabled = false;
                }

                var layer = decorator.AdornerLayer;
                if (layer != null)
                {
                    var container = new AdornerContainer(layer)
                    {
                        Child = dialog
                    };
                    dialog._container = container;
                    dialog.IsClosed = false;
                    layer.Add(container);
                }
            }

            return dialog;
        }

        public static void Close(string token)
        {
            if (_dialogDict.TryGetValue(token, out Dialog dialog))
            {
                dialog.Close();
            }
        }

        public void Close()
        {
            if (string.IsNullOrEmpty(_token))
            {
                Close(WindowHelper.GetActiveWindow());
            }
            else if (_containerDict.TryGetValue(_token, out var element))
            {
                Close(element);
                _dialogDict.Remove(_token);
            }
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            _backElement = GetTemplateChild(BackElement) as Border;
        }

        protected override void OnMouseLeftButtonUp(MouseButtonEventArgs e)
        {
            if (GetMaskCanClose(this) && _backElement is { IsMouseDirectlyOver: true })
            {
                Close();
            }
        }

        private void Close(DependencyObject element)
        {
            if (element != null && _container != null)
            {
                var decorator = VisualHelper.GetChild<AdornerDecorator>(element);
                if (decorator != null)
                {
                    if (decorator.Child != null)
                    {
                        decorator.Child.IsEnabled = true;
                    }
                    var layer = decorator.AdornerLayer;
                    layer?.Remove(_container);
                    IsClosed = true;
                }
            }
        }
    }
}
