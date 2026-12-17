using Contellation.Custom.Controls.ToastNotifications;
using Contellation.Custom.Enums.Control;
using Contellation.Custom.Extensions.Controls;
using Contellation.Custom.Extensions.Inputs.Commands;
using Contellation.Custom.Helpers;
using Contellation.Custom.Helpers.Control;
using Contellation.Custom.Interactivities.Layouts;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Threading;

namespace Contellation.Custom.Controls
{
    [TemplatePart(Name = ElementPanelMore, Type = typeof(Panel))]
    [TemplatePart(Name = ElementGridMain, Type = typeof(Grid))]
    [TemplatePart(Name = ElementButtonClose, Type = typeof(Button))]
    public class Toast : Control
    {
        private const string ElementPanelMore = "PART_PanelMore";
        private const string ElementGridMain = "PART_GridMain";
        private const string ElementButtonClose = "PART_ButtonClose";
        private const int MinWaitTime = 2;

        public static readonly DependencyProperty GrowlParentProperty = DependencyProperty.RegisterAttached(
            "GrowlParent", typeof(bool), typeof(Toast), new PropertyMetadata(false, (o, args) =>
            {
                if ((bool)args.NewValue && o is Panel panel)
                {
                    SetGrowlPanel(panel);
                }
            }));
        public static readonly DependencyProperty ShowModeProperty = DependencyProperty.RegisterAttached(
            "ShowMode", typeof(ToastShowMode), typeof(Toast),
            new FrameworkPropertyMetadata(default(ToastShowMode), FrameworkPropertyMetadataOptions.Inherits));
        public static readonly DependencyProperty ShowDateTimeProperty = DependencyProperty.Register(
            nameof(ShowDateTime), typeof(bool), typeof(Toast), new PropertyMetadata(true));
        public static readonly DependencyProperty MessageProperty = DependencyProperty.Register(
            nameof(Message), typeof(string), typeof(Toast), new PropertyMetadata(default(string)));
        public static readonly DependencyProperty TimeProperty = DependencyProperty.Register(
            nameof(Time), typeof(DateTime), typeof(Toast), new PropertyMetadata(default(DateTime)));
        public static readonly DependencyProperty IconProperty = DependencyProperty.Register(
            nameof(Icon), typeof(Geometry), typeof(Toast), new PropertyMetadata(default(Geometry)));
        public static readonly DependencyProperty IconBrushProperty = DependencyProperty.Register(
            nameof(IconBrush), typeof(Brush), typeof(Toast), new PropertyMetadata(default(Brush)));
        public static readonly DependencyProperty TypeProperty = DependencyProperty.Register(
            nameof(Type), typeof(ToastType), typeof(Toast), new PropertyMetadata(default(ToastType)));
        public static readonly DependencyProperty TokenProperty = DependencyProperty.RegisterAttached(
            "Token", typeof(string), typeof(Toast), new PropertyMetadata(default(string), OnTokenChanged));
        internal static readonly DependencyProperty CancelStrProperty = DependencyProperty.Register(
            nameof(CancelStr), typeof(string), typeof(Toast), new PropertyMetadata(default(string)));
        internal static readonly DependencyProperty ConfirmStrProperty = DependencyProperty.Register(
            nameof(ConfirmStr), typeof(string), typeof(Toast), new PropertyMetadata(default(string)));
        private static readonly DependencyProperty IsCreatedAutomaticallyProperty = DependencyProperty.RegisterAttached(
            "IsCreatedAutomatically", typeof(bool), typeof(Toast), new PropertyMetadata(false));
        private static ToastWindow ToastWindow;
        private static readonly Dictionary<string, Panel> PanelDic = new();

        private Panel _panelMore;
        private Grid _gridMain;
        private Button _buttonClose;
        private bool _showCloseButton;
        private bool _staysOpen;
        private int _waitTime = 6;

        private int _tickCount;

        private DispatcherTimer _timerClose;

        public static Panel ToastPanel { get; set; }

        public ToastType Type
        {
            get => (ToastType)GetValue(TypeProperty);
            set => SetValue(TypeProperty, value);
        }

        public bool ShowDateTime
        {
            get => (bool)GetValue(ShowDateTimeProperty);
            set => SetValue(ShowDateTimeProperty, (value));
        }

        public string Message
        {
            get => (string)GetValue(MessageProperty);
            set => SetValue(MessageProperty, value);
        }

        public DateTime Time
        {
            get => (DateTime)GetValue(TimeProperty);
            set => SetValue(TimeProperty, value);
        }

        public Geometry Icon
        {
            get => (Geometry)GetValue(IconProperty);
            set => SetValue(IconProperty, value);
        }

        public Brush IconBrush
        {
            get => (Brush)GetValue(IconBrushProperty);
            set => SetValue(IconBrushProperty, value);
        }

        internal string CancelStr
        {
            get => (string)GetValue(CancelStrProperty);
            set => SetValue(CancelStrProperty, value);
        }

        internal string ConfirmStr
        {
            get => (string)GetValue(ConfirmStrProperty);
            set => SetValue(ConfirmStrProperty, value);
        }

        private Func<bool, bool> ActionBeforeClose { get; set; }

        public Toast()
        {
            CommandBindings.Add(new CommandBinding(ControlCommands.Close, ButtonClose_OnClick));
            CommandBindings.Add(new CommandBinding(ControlCommands.Cancel, ButtonCancel_OnClick));
            CommandBindings.Add(new CommandBinding(ControlCommands.Confirm, ButtonOk_OnClick));
        }

        public static void Register(string token, Panel panel)
        {
            if (string.IsNullOrEmpty(token) || panel == null) return;
            PanelDic[token] = panel;
            InitGrowlPanel(panel);
        }

        public static void Unregister(string token, Panel panel)
        {
            if (string.IsNullOrEmpty(token) || panel == null) return;

            if (PanelDic.ContainsKey(token))
            {
                if (ReferenceEquals(PanelDic[token], panel))
                {
                    PanelDic.Remove(token);
                    panel.ContextMenu = null;
                    panel.SetCurrentValue(PanelElement.FluidMoveBehaviorProperty, DependencyProperty.UnsetValue);
                }
            }
        }

        public static void Unregister(Panel panel)
        {
            if (panel == null) return;
            var first = PanelDic.FirstOrDefault(item => ReferenceEquals(panel, item.Value));
            if (!string.IsNullOrEmpty(first.Key))
            {
                PanelDic.Remove(first.Key);
                panel.ContextMenu = null;
                panel.SetCurrentValue(PanelElement.FluidMoveBehaviorProperty, DependencyProperty.UnsetValue);
            }
        }

        public static void Unregister(string token)
        {
            if (string.IsNullOrEmpty(token)) return;

            if (PanelDic.ContainsKey(token))
            {
                var panel = PanelDic[token];
                PanelDic.Remove(token);
                panel.ContextMenu = null;
                panel.SetCurrentValue(PanelElement.FluidMoveBehaviorProperty, DependencyProperty.UnsetValue);
            }
        }

        protected override void OnMouseEnter(MouseEventArgs e)
        {
            base.OnMouseEnter(e);

            _buttonClose.Show(_showCloseButton);
        }

        protected override void OnMouseLeave(MouseEventArgs e)
        {
            base.OnMouseLeave(e);

            _buttonClose.Collapse();
        }

        public override void OnApplyTemplate()
        {
            base.OnApplyTemplate();

            _panelMore = GetTemplateChild(ElementPanelMore) as Panel;
            _gridMain = GetTemplateChild(ElementGridMain) as Grid;
            _buttonClose = GetTemplateChild(ElementButtonClose) as Button;

            CheckNull();
            Update();
        }

        private void CheckNull()
        {
            if (_panelMore == null || _gridMain == null || _buttonClose == null) throw new Exception();
        }

        private static void OnTokenChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            if (d is Panel panel)
            {
                if (e.NewValue == null)
                {
                    Unregister(panel);
                }
                else
                {
                    Register(e.NewValue.ToString(), panel);
                }
            }
        }

        public static void SetToken(DependencyObject element, string value) => element.SetValue(TokenProperty, value);

        public static string GetToken(DependencyObject element) => (string)element.GetValue(TokenProperty);

        public static void SetShowMode(DependencyObject element, ToastShowMode value) => element.SetValue(ShowModeProperty, value);

        public static ToastShowMode GetShowMode(DependencyObject element) => (ToastShowMode)element.GetValue(ShowModeProperty);

        public static void SetGrowlParent(DependencyObject element, bool value) => element.SetValue(GrowlParentProperty, (value));

        public static bool GetGrowlParent(DependencyObject element) => (bool)element.GetValue(GrowlParentProperty);

        private static void SetIsCreatedAutomatically(DependencyObject element, bool value) => element.SetValue(IsCreatedAutomaticallyProperty, (value));

        private static bool GetIsCreatedAutomatically(DependencyObject element) => (bool)element.GetValue(IsCreatedAutomaticallyProperty);

        private void StartTimer()
        {
            _timerClose = new DispatcherTimer
            {
                Interval = TimeSpan.FromSeconds(1)
            };
            _timerClose.Tick += delegate
            {
                if (IsMouseOver)
                {
                    _tickCount = 0;
                    return;
                }

                _tickCount++;
                if (_tickCount >= _waitTime)
                {
                    Close(true);
                }
            };
            _timerClose.Start();
        }

        /// <summary>
        ///     消息容器
        /// </summary>
        /// <param name="panel"></param>
        private static void SetGrowlPanel(Panel panel)
        {
            ToastPanel = panel;
            InitGrowlPanel(panel);
        }

        private static void InitGrowlPanel(Panel panel)
        {
            if (panel == null) return;

            var menuItem = new MenuItem();

            menuItem.Click += (s, e) =>
            {
                foreach (var item in panel.Children.OfType<Toast>())
                {
                    item.Close(false);
                }
            };
            panel.ContextMenu = new ContextMenu
            {
                Items =
            {
                menuItem
            }
            };

            PanelElement.SetFluidMoveBehavior(panel, ResourceHelper.GetResourceInternal<FluidMoveBehavior>("BehaviorXY400"));
        }

        private void Update()
        {
            if (DesignerHelper.IsInDesignMode) return;

            if (Type == ToastType.Ask)
            {
                _panelMore.IsEnabled = true;
                _panelMore.Show();
            }

            var transform = new TranslateTransform
            {
                X = FlowDirection == FlowDirection.LeftToRight ? MaxWidth : -MaxWidth
            };
            _gridMain.RenderTransform = transform;
            transform.BeginAnimation(TranslateTransform.XProperty, AnimationHelper.CreateAnimation(0));
            if (!_staysOpen) StartTimer();
        }

        private static void ShowInternal(Panel panel, UIElement growl)
        {
            if (panel is null)
            {
                return;
            }

            if (GetShowMode(panel) == ToastShowMode.Prepend)
            {
                panel.Children.Insert(0, growl);
            }
            else
            {
                panel.Children.Add(growl);
            }
        }

        private static void ShowGlobal(ToastInfo growlInfo)
        {
            Application.Current.Dispatcher?.Invoke(
#if NET40
            new Action(
#endif
                    () =>
                    {
                        if (ToastWindow == null)
                        {
                            ToastWindow = new ToastWindow();
                            ToastWindow.Show();
                            InitGrowlPanel(ToastWindow.ToastPanel);
                            ToastWindow.Init();
                        }

                        ToastWindow.Show(true);

                        var ctl = new Toast
                        {
                            Message = growlInfo.Message,
                            Time = DateTime.Now,
                            Icon = ResourceHelper.GetResource<Geometry>(growlInfo.IconKey) ?? growlInfo.Icon,
                            IconBrush = ResourceHelper.GetResource<Brush>(growlInfo.IconBrushKey) ?? growlInfo.IconBrush,
                            _showCloseButton = growlInfo.ShowCloseButton,
                            ActionBeforeClose = growlInfo.ActionBeforeClose,
                            _staysOpen = growlInfo.StaysOpen,
                            ShowDateTime = growlInfo.ShowDateTime,
                            ConfirmStr = growlInfo.ConfirmStr,
                            CancelStr = growlInfo.CancelStr,
                            Type = growlInfo.Type,
                            _waitTime = Math.Max(growlInfo.WaitTime, MinWaitTime),
                            FlowDirection = growlInfo.FlowDirection
                        };

                        ShowInternal(ToastWindow.ToastPanel, ctl);
                    }
#if NET40
            )
#endif
            );
        }

        /// <summary>
        ///     显示信息
        /// </summary>
        /// <param name="growlInfo"></param>
        private static void Show(ToastInfo growlInfo)
        {
            (Application.Current.Dispatcher ?? growlInfo.Dispatcher)?.Invoke(
#if NET40
            new Action(
#endif
                    () =>
                    {
                        var ctl = new Toast
                        {
                            Message = growlInfo.Message,
                            Time = DateTime.Now,
                            Icon = ResourceHelper.GetResource<Geometry>(growlInfo.IconKey) ?? growlInfo.Icon,
                            IconBrush = ResourceHelper.GetResource<Brush>(growlInfo.IconBrushKey) ?? growlInfo.IconBrush,
                            _showCloseButton = growlInfo.ShowCloseButton,
                            ActionBeforeClose = growlInfo.ActionBeforeClose,
                            _staysOpen = growlInfo.StaysOpen,
                            ShowDateTime = growlInfo.ShowDateTime,
                            ConfirmStr = growlInfo.ConfirmStr,
                            CancelStr = growlInfo.CancelStr,
                            Type = growlInfo.Type,
                            _waitTime = Math.Max(growlInfo.WaitTime, MinWaitTime)
                        };

                        if (!string.IsNullOrEmpty(growlInfo.Token))
                        {
                            if (PanelDic.TryGetValue(growlInfo.Token, out var panel))
                            {
                                ShowInternal(panel, ctl);
                            }
                        }
                        else
                        {
                            // GrowlPanel is null, we create it automatically
                            ToastPanel ??= CreateDefaultPanel();
                            ShowInternal(ToastPanel, ctl);
                        }
                    }
#if NET40
            )
#endif
            );
        }

        private static Panel CreateDefaultPanel()
        {
            FrameworkElement element = WindowHelper.GetActiveWindow();
            var decorator = VisualHelper.GetChild<AdornerDecorator>(element);

            if (decorator != null)
            {
                var layer = decorator.AdornerLayer;
                if (layer != null)
                {
                    var panel = new StackPanel
                    {
                        VerticalAlignment = VerticalAlignment.Top
                    };

                    InitGrowlPanel(panel);
                    SetIsCreatedAutomatically(panel, true);

                    var scrollViewer = new ScrollViewer
                    {
                        HorizontalAlignment = HorizontalAlignment.Right,
                        VerticalScrollBarVisibility = ScrollBarVisibility.Hidden,
                        IsInertiaEnabled = true,
                        IsPenetrating = true,
                        Content = panel
                    };

                    var container = new AdornerContainer(layer)
                    {
                        Child = scrollViewer
                    };

                    layer.Add(container);

                    return panel;
                }
            }

            return null;
        }

        private static void RemoveDefaultPanel(Panel panel)
        {
            FrameworkElement element = WindowHelper.GetActiveWindow();
            var decorator = VisualHelper.GetChild<AdornerDecorator>(element);

            if (decorator != null)
            {
                var layer = decorator.AdornerLayer;
                var adorner = VisualHelper.GetParent<Adorner>(panel);

                if (adorner != null)
                {
                    layer?.Remove(adorner);
                }
            }
        }

        private static void InitGrowlInfo(ref ToastInfo growlInfo, ToastType infoType)
        {
            if (growlInfo == null) throw new ArgumentNullException(nameof(growlInfo));
            growlInfo.Type = infoType;

            switch (infoType)
            {
                case ToastType.Success:
                    if (!growlInfo.IsCustom)
                    {
                        growlInfo.IconKey = "SuccessGeometry";
                        growlInfo.IconBrushKey = "SuccessBrush";
                    }
                    else
                    {
                        growlInfo.IconKey ??= "SuccessGeometry";
                        growlInfo.IconBrushKey ??= "SuccessBrush";
                    }
                    break;
                case ToastType.Info:
                    if (!growlInfo.IsCustom)
                    {
                        growlInfo.IconKey = "InfoGeometry";
                        growlInfo.IconBrushKey = "InfoBrush";
                    }
                    else
                    {
                        growlInfo.IconKey ??= "InfoGeometry";
                        growlInfo.IconBrushKey ??= "InfoBrush";
                    }
                    break;
                case ToastType.Warning:
                    if (!growlInfo.IsCustom)
                    {
                        growlInfo.IconKey = "WarningGeometry";
                        growlInfo.IconBrushKey = "WarningBrush";
                    }
                    else
                    {
                        growlInfo.IconKey ??= "WarningGeometry";
                        growlInfo.IconBrushKey ??= "WarningBrush";
                    }
                    break;
                case ToastType.Error:
                    if (!growlInfo.IsCustom)
                    {
                        growlInfo.IconKey = "ErrorGeometry";
                        growlInfo.IconBrushKey = "DangerBrush";
                        growlInfo.StaysOpen = true;
                    }
                    else
                    {
                        growlInfo.IconKey ??= "ErrorGeometry";
                        growlInfo.IconBrushKey ??= "DangerBrush";
                    }
                    break;
                case ToastType.Fatal:
                    if (!growlInfo.IsCustom)
                    {
                        growlInfo.IconKey = "FatalGeometry";
                        growlInfo.IconBrushKey = "PrimaryTextBrush";
                        growlInfo.StaysOpen = true;
                        growlInfo.ShowCloseButton = false;
                    }
                    else
                    {
                        growlInfo.IconKey ??= "FatalGeometry";
                        growlInfo.IconBrushKey ??= "PrimaryTextBrush";
                    }
                    break;
                case ToastType.Ask:
                    growlInfo.StaysOpen = true;
                    growlInfo.ShowCloseButton = false;
                    if (!growlInfo.IsCustom)
                    {
                        growlInfo.IconKey = "AskGeometry";
                        growlInfo.IconBrushKey = "AccentBrush";
                    }
                    else
                    {
                        growlInfo.IconKey ??= "AskGeometry";
                        growlInfo.IconBrushKey ??= "AccentBrush";
                    }
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(infoType), infoType, null);
            }
        }

        public static void Success(string message, string token = "") => Success(new ToastInfo
        {
            Message = message,
            Token = token
        });

        public static void Success(ToastInfo growlInfo)
        {
            InitGrowlInfo(ref growlInfo, ToastType.Success);
            Show(growlInfo);
        }

        public static void SuccessGlobal(string message) => SuccessGlobal(new ToastInfo
        {
            Message = message
        });

        public static void SuccessGlobal(ToastInfo growlInfo)
        {
            InitGrowlInfo(ref growlInfo, ToastType.Success);
            ShowGlobal(growlInfo);
        }

        public static void Info(string message, string token = "") => Info(new ToastInfo
        {
            Message = message,
            Token = token
        });

        public static void Info(ToastInfo growlInfo)
        {
            InitGrowlInfo(ref growlInfo, ToastType.Info);
            Show(growlInfo);
        }

        public static void InfoGlobal(string message) => InfoGlobal(new ToastInfo
        {
            Message = message
        });

        public static void InfoGlobal(ToastInfo growlInfo)
        {
            InitGrowlInfo(ref growlInfo, ToastType.Info);
            ShowGlobal(growlInfo);
        }

        public static void Warning(string message, string token = "") => Warning(new ToastInfo
        {
            Message = message,
            Token = token
        });

        public static void Warning(ToastInfo growlInfo)
        {
            InitGrowlInfo(ref growlInfo, ToastType.Warning);
            Show(growlInfo);
        }

        public static void WarningGlobal(string message) => WarningGlobal(new ToastInfo
        {
            Message = message
        });

        public static void WarningGlobal(ToastInfo growlInfo)
        {
            InitGrowlInfo(ref growlInfo, ToastType.Warning);
            ShowGlobal(growlInfo);
        }

        public static void Error(string message, string token = "") => Error(new ToastInfo
        {
            Message = message,
            Token = token
        });

        public static void Error(ToastInfo growlInfo)
        {
            InitGrowlInfo(ref growlInfo, ToastType.Error);
            Show(growlInfo);
        }

        public static void ErrorGlobal(string message) => ErrorGlobal(new ToastInfo
        {
            Message = message
        });

        public static void ErrorGlobal(ToastInfo growlInfo)
        {
            InitGrowlInfo(ref growlInfo, ToastType.Error);
            ShowGlobal(growlInfo);
        }

        public static void Fatal(string message, string token = "") => Fatal(new ToastInfo
        {
            Message = message,
            Token = token
        });

        public static void Fatal(ToastInfo growlInfo)
        {
            InitGrowlInfo(ref growlInfo, ToastType.Fatal);
            Show(growlInfo);
        }

        public static void FatalGlobal(string message) => FatalGlobal(new ToastInfo
        {
            Message = message
        });

        public static void FatalGlobal(ToastInfo growlInfo)
        {
            InitGrowlInfo(ref growlInfo, ToastType.Fatal);
            ShowGlobal(growlInfo);
        }

        public static void Ask(string message, Func<bool, bool> actionBeforeClose, string token = "") => Ask(new ToastInfo
        {
            Message = message,
            ActionBeforeClose = actionBeforeClose,
            Token = token
        });

        public static void Ask(ToastInfo growlInfo)
        {
            InitGrowlInfo(ref growlInfo, ToastType.Ask);
            Show(growlInfo);
        }

        public static void AskGlobal(string message, Func<bool, bool> actionBeforeClose) => AskGlobal(new ToastInfo
        {
            Message = message,
            ActionBeforeClose = actionBeforeClose
        });

        public static void AskGlobal(ToastInfo growlInfo)
        {
            InitGrowlInfo(ref growlInfo, ToastType.Ask);
            ShowGlobal(growlInfo);
        }

        private void ButtonClose_OnClick(object sender, RoutedEventArgs e) => Close(false);

        private void Close(bool invokeParam)
        {
            if (ActionBeforeClose?.Invoke(invokeParam) == false)
            {
                return;
            }

            _timerClose?.Stop();
            var transform = new TranslateTransform();
            _gridMain.RenderTransform = transform;
            var animation = AnimationHelper.CreateAnimation(FlowDirection == FlowDirection.LeftToRight ? ActualWidth : -ActualWidth);
            animation.Completed += (s, e) =>
            {
                if (Parent is Panel panel)
                {
                    panel.Children.Remove(this);

                    if (ToastWindow != null)
                    {
                        if (ToastWindow.ToastPanel != null && ToastWindow.ToastPanel.Children.Count == 0)
                        {
                            ToastWindow.Close();
                            ToastWindow = null;
                        }
                    }
                    else
                    {
                        if (ToastPanel != null && ToastPanel.Children.Count == 0 && GetIsCreatedAutomatically(ToastPanel))
                        {
                            // If the count of children is zero, we need to remove the panel, provided that the panel was created automatically  
                            RemoveDefaultPanel(ToastPanel);
                            ToastPanel = null;
                        }
                    }
                }
            };
            transform.BeginAnimation(TranslateTransform.XProperty, animation);
        }

        public static void Clear(string token = "")
        {
            if (!string.IsNullOrEmpty(token))
            {
                if (PanelDic.TryGetValue(token, out var panel))
                {
                    Clear(panel);
                }
            }
            else
            {
                Clear(ToastPanel);
            }
        }

        private static void Clear(Panel panel) => panel?.Children.Clear();

        public static void ClearGlobal()
        {
            if (ToastWindow == null) return;
            Clear(ToastWindow.ToastPanel);
            ToastWindow.Close();
            ToastWindow = null;
        }

        private void ButtonCancel_OnClick(object sender, RoutedEventArgs e) => Close(false);

        private void ButtonOk_OnClick(object sender, RoutedEventArgs e) => Close(true);
    }
}
