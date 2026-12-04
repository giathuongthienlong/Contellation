using Contellation.Custom.Controls.Windows;
using Contellation.Custom.Enums.Control;
using Contellation.Custom.Extensions.Inputs;
using Contellation.Custom.Interops.Unsafes;
using System.ComponentModel;
using System.Windows;

namespace Contellation.Custom.Controls
{
    /// <summary>
    /// Customized window for notifications.
    /// </summary>
    public class MessageBox : Window
    {
        /// <summary>
        /// Dùng style mặc định của chính <see cref="MessageBox"/> (Themes/Generic.xaml) thay vì style của lớp cha.
        /// </summary>
        static MessageBox()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(MessageBox), new FrameworkPropertyMetadata(typeof(MessageBox)));
        }

        /// <summary>
        /// Gets or sets a value indicating whether to show the <see cref="System.Windows.Window.Title"/> in <see cref="TitleBar"/>.
        /// </summary>
        public bool ShowTitle
        {
            get { return (bool)GetValue(ShowTitleProperty); }
            set { SetValue(ShowTitleProperty, value); }
        }
        /// <summary>Identifies the <see cref="ShowTitle"/> dependency property.</summary>
        public static readonly DependencyProperty ShowTitleProperty = DependencyProperty.Register(nameof(ShowTitle),
            typeof(bool), typeof(MessageBox), new PropertyMetadata(true));

        /// <summary>
        /// Gets or sets the text to display on the primary button.
        /// </summary>
        public string PrimaryButtonText
        {
            get { return (string)GetValue(PrimaryButtonTextProperty); }
            set { SetValue(PrimaryButtonTextProperty, value); }
        }
        /// <summary>Identifies the <see cref="PrimaryButtonText"/> dependency property.</summary>
        public static readonly DependencyProperty PrimaryButtonTextProperty = DependencyProperty.Register(nameof(PrimaryButtonText),
            typeof(string), typeof(MessageBox), new PropertyMetadata(string.Empty));

        /// <summary>
        /// Gets or sets the text to be displayed on the secondary button.
        /// </summary>
        public string SecondaryButtonText
        {
            get { return (string)GetValue(SecondaryButtonTextProperty); }
            set { SetValue(SecondaryButtonTextProperty, value); }
        }
        /// <summary>Identifies the <see cref="SecondaryButtonText"/> dependency property.</summary>
        public static readonly DependencyProperty SecondaryButtonTextProperty = DependencyProperty.Register(nameof(SecondaryButtonText),
            typeof(string), typeof(MessageBox), new PropertyMetadata(string.Empty));

        /// <summary>
        /// Gets or sets the text to display on the close button.
        /// </summary>
        public string CloseButtonText
        {
            get { return (string)GetValue(CloseButtonTextProperty); }
            set { SetValue(CloseButtonTextProperty, value); }
        }
        /// <summary>Identifies the <see cref="CloseButtonText"/> dependency property.</summary>
        public static readonly DependencyProperty CloseButtonTextProperty = DependencyProperty.Register(nameof(CloseButtonText),
            typeof(string), typeof(MessageBox), new PropertyMetadata("Close"));

        /// <summary>
        /// Gets or sets the <see cref="ControlAppearance"/> on the primary button
        /// </summary>
        public ControlAppearance PrimaryButtonAppearance
        {
            get { return (ControlAppearance)GetValue(PrimaryButtonAppearanceProperty); }
            set { SetValue(PrimaryButtonAppearanceProperty, value); }
        }
        /// <summary>Identifies the <see cref="PrimaryButtonAppearance"/> dependency property.</summary>
        public static readonly DependencyProperty PrimaryButtonAppearanceProperty = DependencyProperty.Register(nameof(PrimaryButtonAppearance),
            typeof(ControlAppearance), typeof(MessageBox), new PropertyMetadata(ControlAppearance.Primary));

        /// <summary>
        /// Gets or sets the <see cref="ControlAppearance"/> on the secondary button
        /// </summary>
        public ControlAppearance SecondaryButtonAppearance
        {
            get { return (ControlAppearance)GetValue(SecondaryButtonAppearanceProperty); }
            set { SetValue(SecondaryButtonAppearanceProperty, value); }
        }
        /// <summary>Identifies the <see cref="SecondaryButtonAppearance"/> dependency property.</summary>
        public static readonly DependencyProperty SecondaryButtonAppearanceProperty = DependencyProperty.Register(nameof(SecondaryButtonAppearance),
            typeof(ControlAppearance), typeof(MessageBox), new PropertyMetadata(ControlAppearance.Secondary));

        /// <summary>
        /// Gets or sets the <see cref="ControlAppearance"/> on the close button
        /// </summary>
        public ControlAppearance CloseButtonAppearance
        {
            get { return (ControlAppearance)GetValue(CloseButtonAppearanceProperty); }
            set { SetValue(CloseButtonAppearanceProperty, value); }
        }
        /// <summary>Identifies the <see cref="CloseButtonAppearance"/> dependency property.</summary>
        public static readonly DependencyProperty CloseButtonAppearanceProperty = DependencyProperty.Register(nameof(CloseButtonAppearance),
            typeof(ControlAppearance), typeof(MessageBox), new PropertyMetadata(ControlAppearance.Secondary));

        /// <summary>
        /// Gets or sets a value indicating whether the <see cref="MessageBox"/> secondary button is enabled.
        /// </summary>
        public bool IsPrimaryButtonEnabled
        {
            get { return (bool)GetValue(IsPrimaryButtonEnabledProperty); }
            set { SetValue(IsPrimaryButtonEnabledProperty, value); }
        }
        /// <summary>Identifies the <see cref="IsPrimaryButtonEnabled"/> dependency property.</summary>
        public static readonly DependencyProperty IsPrimaryButtonEnabledProperty = DependencyProperty.Register(nameof(IsPrimaryButtonEnabled),
            typeof(bool), typeof(MessageBox), new PropertyMetadata(true));

        /// <summary>
        /// Gets or sets a value indicating whether the <see cref="MessageBox"/> primary button is enabled.
        /// </summary>
        public bool IsSecondaryButtonEnabled
        {
            get { return (bool)GetValue(IsSecondaryButtonEnabledProperty); }
            set { SetValue(IsSecondaryButtonEnabledProperty, value); }
        }
        /// <summary>Identifies the <see cref="IsSecondaryButtonEnabled"/> dependency property.</summary>
        public static readonly DependencyProperty IsSecondaryButtonEnabledProperty = DependencyProperty.Register(nameof(IsSecondaryButtonEnabled),
            typeof(bool), typeof(MessageBox), new PropertyMetadata(true));

        /// <summary>
        /// Gets the command triggered after clicking the button on the Footer.
        /// </summary>
        public IRelayCommand TemplateButtonCommand => (IRelayCommand)GetValue(TemplateButtonCommandProperty);
        /// <summary>Identifies the <see cref="TemplateButtonCommand"/> dependency property.</summary>
        public static readonly DependencyProperty TemplateButtonCommandProperty = DependencyProperty.Register(nameof(TemplateButtonCommand),
            typeof(IRelayCommand), typeof(MessageBox), new PropertyMetadata(null));

        ///// <summary>
        ///// Gets or sets the <see cref="SymbolRegular"/> on the primary button
        ///// </summary>
        //public SymbolRegular PrimaryButtonIcon
        //{
        //    get => (SymbolRegular)GetValue(PrimaryButtonIconProperty);
        //    set => SetValue(PrimaryButtonIconProperty, value);
        //}

        ///// <summary>
        ///// Gets or sets the <see cref="SymbolRegular"/> on the secondary button
        ///// </summary>
        //public SymbolRegular SecondaryButtonIcon
        //{
        //    get => (SymbolRegular)GetValue(SecondaryButtonIconProperty);
        //    set => SetValue(SecondaryButtonIconProperty, value);
        //}

        ///// <summary>
        ///// Gets or sets the <see cref="SymbolRegular"/> on the close button
        ///// </summary>
        //public SymbolRegular CloseButtonIcon
        //{
        //    get => (SymbolRegular)GetValue(CloseButtonIconProperty);
        //    set => SetValue(CloseButtonIconProperty, value);
        //}

        ///// <summary>Identifies the <see cref="PrimaryButtonIcon"/> dependency property.</summary>
        //public static readonly DependencyProperty PrimaryButtonIconProperty = DependencyProperty.Register(
        //    nameof(PrimaryButtonIcon),
        //    typeof(SymbolRegular),
        //    typeof(MessageBox),
        //    new PropertyMetadata(SymbolRegular.Empty)
        //);

        ///// <summary>Identifies the <see cref="SecondaryButtonIcon"/> dependency property.</summary>
        //public static readonly DependencyProperty SecondaryButtonIconProperty = DependencyProperty.Register(
        //    nameof(SecondaryButtonIcon),
        //    typeof(SymbolRegular),
        //    typeof(MessageBox),
        //    new PropertyMetadata(SymbolRegular.Empty)
        //);

        ///// <summary>Identifies the <see cref="CloseButtonIcon"/> dependency property.</summary>
        //public static readonly DependencyProperty CloseButtonIconProperty = DependencyProperty.Register(
        //    nameof(CloseButtonIcon),
        //    typeof(SymbolRegular),
        //    typeof(MessageBox),
        //    new PropertyMetadata(SymbolRegular.Empty)
        //);

        /// <summary>
        /// Initializes a new instance of the <see cref="MessageBox"/> class.
        /// </summary>
        public MessageBox()
        {
            Topmost = true;
            SetValue(TemplateButtonCommandProperty, new RelayCommand<Enums.Control.MessageBoxButton>(OnButtonClick));

            PreviewMouseDoubleClick += static (_, args) => args.Handled = true;

            Loaded += static (sender, _) =>
            {
                var self = (MessageBox)sender;
                self.OnLoaded();
            };
        }

        protected TaskCompletionSource<Enums.Control.MessageBoxResult>? Tcs { get; set; }

        [Obsolete($"Use {nameof(ShowDialogAsync)} instead")]
        public new void Show()
        {
            throw new InvalidOperationException($"Use {nameof(ShowDialogAsync)} instead");
        }

        [Obsolete($"Use {nameof(ShowDialogAsync)} instead")]
        public new bool? ShowDialog()
        {
            throw new InvalidOperationException($"Use {nameof(ShowDialogAsync)} instead");
        }

        [Obsolete($"Use {nameof(Close)} with MessageBoxResult instead")]
        public new void Close()
        {
            throw new InvalidOperationException($"Use {nameof(Close)} with MessageBoxResult instead");
        }

        /// <summary>
        /// Displays a message box
        /// </summary>
        /// <returns><see cref="MessageBoxResult"/></returns>
        /// <exception cref="TaskCanceledException">Thrown if the operation is canceled.</exception>
        public async Task<Enums.Control.MessageBoxResult> ShowDialogAsync(bool showAsDialog = true, CancellationToken cancellationToken = default)
        {
            Tcs = new TaskCompletionSource<Enums.Control.MessageBoxResult>();
            CancellationTokenRegistration tokenRegistration = cancellationToken.Register(o => Tcs.TrySetCanceled((CancellationToken)o!), cancellationToken);

            try
            {
                RemoveTitleBarAndApplyMica();

                if (showAsDialog)
                {
                    base.ShowDialog();
                }
                else
                {
                    base.Show();
                }

                return await Tcs.Task;
            }
            finally
            {
#if NET6_0_OR_GREATER
                await tokenRegistration.DisposeAsync();
#else
            tokenRegistration.Dispose();
#endif
            }
        }

        /// <summary>
        /// Occurs after Loading event
        /// </summary>
        protected virtual void OnLoaded()
        {
            var rootElement = (UIElement)GetVisualChild(0)!;

            ResizeToContentSize(rootElement);
            CenterWindowOnScreen();
        }

        /// <summary>
        /// Resizes the MessageBox to fit the content's size, including margins.
        /// </summary>
        /// <param name="rootElement">The root element of the MessageBox</param>
        protected virtual void ResizeToContentSize(UIElement rootElement)
        {
            Size desiredSize = rootElement.DesiredSize;

            // left and right margin
            const double margin = 12.0 * 2;

            SetCurrentValue(WidthProperty, desiredSize.Width + margin);
            SetCurrentValue(HeightProperty, desiredSize.Height);

            ResizeWidth(rootElement);
            ResizeHeight(rootElement);
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            base.OnClosing(e);

            if (e.Cancel) { return; }

            _ = Tcs?.TrySetResult(Enums.Control.MessageBoxResult.None);
        }

        protected virtual void CenterWindowOnScreen()
        {
            /* TODO: MessageBox should be displayed on the window on which the application */
            double screenWidth = SystemParameters.PrimaryScreenWidth;
            double screenHeight = SystemParameters.PrimaryScreenHeight;

            SetCurrentValue(LeftProperty, (screenWidth / 2) - (Width / 2));
            SetCurrentValue(TopProperty, (screenHeight / 2) - (Height / 2));
        }

        /// <summary>
        /// Occurs after the <see cref="MessageBoxButton"/> is clicked
        /// </summary>
        /// <param name="button">The MessageBox button</param>
        protected virtual void OnButtonClick(Enums.Control.MessageBoxButton button)
        {
            Enums.Control.MessageBoxResult result = button switch
            {
                Enums.Control.MessageBoxButton.Primary => Enums.Control.MessageBoxResult.Primary,
                Enums.Control.MessageBoxButton.Secondary => Enums.Control.MessageBoxResult.Secondary,
                _ => Enums.Control.MessageBoxResult.None
            };

            _ = Tcs?.TrySetResult(result);
            base.Close();
        }

        private void RemoveTitleBarAndApplyMica()
        {
            _ = UnsafeNativeMethods.RemoveWindowTitlebarContents(this);
            _ = WindowBackdrop.ApplyBackdrop(this, WindowBackdropType.Mica);
        }

        private void ResizeWidth(UIElement element)
        {
            if (Width <= MaxWidth) { return; }

            SetCurrentValue(WidthProperty, MaxWidth);
            element.UpdateLayout();

            SetCurrentValue(HeightProperty, element.DesiredSize.Height);

            if (Height > MaxHeight)
            {
                SetCurrentValue(MaxHeightProperty, Height);
            }
        }

        private void ResizeHeight(UIElement element)
        {
            if (Height <= MaxHeight) { return; }

            SetCurrentValue(HeightProperty, MaxHeight);
            element.UpdateLayout();

            SetCurrentValue(WidthProperty, element.DesiredSize.Width);

            if (Width > MaxWidth)
            {
                SetCurrentValue(MaxWidthProperty, Width);
            }
        }
    }
}
