using Contellation.Custom.Events;
using System.Windows.Controls;
using System.Windows.Input;

namespace Contellation.Custom.Controls
{
    [TemplatePart(Name = ElementButtonConfirm, Type = typeof(Button))]
    [TemplatePart(Name = ElementClockPresenter, Type = typeof(ContentPresenter))]
    [TemplatePart(Name = ElementCalendarPresenter, Type = typeof(ContentPresenter))]
    public class CalendarWithClock : Control
    {
        /// <summary>
        /// Dùng style mặc định của chính <see cref="CalendarWithClock"/> (Themes/Generic.xaml) thay vì style của lớp cha.
        /// </summary>
        static CalendarWithClock()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(CalendarWithClock), new FrameworkPropertyMetadata(typeof(CalendarWithClock)));
        }


        private Button _buttonConfirm = null!;
        private const string ElementButtonConfirm = "PART_ButtonConfirm";

        private ContentPresenter _clockPresenter = null!;
        private const string ElementClockPresenter = "PART_ClockPresenter";

        private ContentPresenter _calendarPresenter = null!;
        private const string ElementCalendarPresenter = "PART_CalendarPresenter";


        private ListClock _clock = null!;

        private Calendar _calendar = null!;


        private bool _isLoaded;

        private IDictionary<DependencyProperty, bool> _isHandlerSuspended = null!;

        public event EventHandler<FunctionEventArgs<DateTime?>> SelectedDateTimeChanged
        {
            add => AddHandler(SelectedDateTimeChangedEvent, value);
            remove => RemoveHandler(SelectedDateTimeChangedEvent, value);
        }
        public static readonly RoutedEvent SelectedDateTimeChangedEvent = EventManager.RegisterRoutedEvent(nameof(SelectedDateTimeChanged),
            RoutingStrategy.Direct, typeof(EventHandler<FunctionEventArgs<DateTime?>>), typeof(CalendarWithClock));


        public event EventHandler<FunctionEventArgs<DateTime>>? DisplayDateTimeChanged;

        public event Action? Confirmed;

        public CalendarWithClock()
        {
            InitCalendarAndClock();
            Loaded += (s, e) =>
            {
                if (_isLoaded) return;
                _isLoaded = true;
                DisplayDateTime = SelectedDateTime ?? DateTime.Now;
            };
        }

        #region Public Properties

        public string DateTimeFormat
        {
            get { return (string)GetValue(DateTimeFormatProperty); }
            set { SetValue(DateTimeFormatProperty, value); }
        }
        public static readonly DependencyProperty DateTimeFormatProperty = DependencyProperty.Register(nameof(DateTimeFormat),
            typeof(string), typeof(CalendarWithClock), new PropertyMetadata("dd-MM-yyyy HH:mm:ss"));
        //typeof(string), typeof(CalendarWithClock), new PropertyMetadata("yyyy-MM-dd HH:mm:ss"));

        public bool ShowConfirmButton
        {
            get { return (bool)GetValue(ShowConfirmButtonProperty); }
            set { SetValue(ShowConfirmButtonProperty, value); }
        }
        public static readonly DependencyProperty ShowConfirmButtonProperty = DependencyProperty.Register(nameof(ShowConfirmButton),
            typeof(bool), typeof(CalendarWithClock), new PropertyMetadata(false));

        public DateTime? SelectedDateTime
        {
            get { return (DateTime?)GetValue(SelectedDateTimeProperty); }
            set { SetValue(SelectedDateTimeProperty, value); }
        }
        public static readonly DependencyProperty SelectedDateTimeProperty = DependencyProperty.Register(nameof(SelectedDateTime),
            typeof(DateTime?), typeof(CalendarWithClock), new PropertyMetadata(default(DateTime?), OnSelectedDateTimeChanged));
        private static void OnSelectedDateTimeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var ctl = (CalendarWithClock)d;
            var v = (DateTime?)e.NewValue;
            // Thêm mới: Đồng bộ lịch và đồng hồ mỗi khi giá trị bên ngoài thay đổi, không chỉ ở lần mở đầu tiên.
            ctl.SyncCalendar(v);
            ctl.OnSelectedDateTimeChanged(new FunctionEventArgs<DateTime?>(SelectedDateTimeChangedEvent, ctl) { Info = v });
        }

        public DateTime DisplayDateTime
        {
            get { return (DateTime)GetValue(DisplayDateTimeProperty); }
            set { SetValue(DisplayDateTimeProperty, value); }
        }
        public static readonly DependencyProperty DisplayDateTimeProperty = DependencyProperty.Register(nameof(DisplayDateTime),
            typeof(DateTime), typeof(CalendarWithClock), new FrameworkPropertyMetadata(DateTime.MinValue, FrameworkPropertyMetadataOptions.BindsTwoWayByDefault, OnDisplayDateTimeChanged));
        private static void OnDisplayDateTimeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var ctl = (CalendarWithClock)d;
            if (ctl.IsHandlerSuspended(DisplayDateTimeProperty)) return;
            var v = (DateTime)e.NewValue;
            ctl._clock.SelectedTime = v;
            ctl._calendar.SelectedDate = v;
            ctl._calendar.DisplayDate = v;
            ctl.OnDisplayDateTimeChanged(new FunctionEventArgs<DateTime>(v));
        }


        #endregion

        #region Public Methods

        public override void OnApplyTemplate()
        {
            if (_buttonConfirm != null)
            {
                _buttonConfirm.Click -= ButtonConfirm_OnClick;
            }

            base.OnApplyTemplate();

            _buttonConfirm = GetTemplateChild(ElementButtonConfirm) as Button;
            _clockPresenter = GetTemplateChild(ElementClockPresenter) as ContentPresenter;
            _calendarPresenter = GetTemplateChild(ElementCalendarPresenter) as ContentPresenter;

            // Sửa (rà soát controls): bỏ CheckNull() ném Exception() trống làm sập ứng dụng khi template tự viết thiếu part;
            // nay part nào có thì gắn part đó (theo quy ước: OnApplyTemplate chịu được part thiếu).
            if (_clockPresenter != null) _clockPresenter.Content = _clock;
            if (_calendarPresenter != null) _calendarPresenter.Content = _calendar;
            if (_buttonConfirm != null) _buttonConfirm.Click += ButtonConfirm_OnClick;
        }

        #endregion

        #region Protected Methods

        protected virtual void OnSelectedDateTimeChanged(FunctionEventArgs<DateTime?> e) => RaiseEvent(e);

        protected virtual void OnDisplayDateTimeChanged(FunctionEventArgs<DateTime> e)
        {
            var handler = DisplayDateTimeChanged;
            handler?.Invoke(this, e);
        }

        #endregion Protected Methods

        #region Private Methods

        private void SetIsHandlerSuspended(DependencyProperty property, bool value)
        {
            if (value)
            {
                _isHandlerSuspended ??= new Dictionary<DependencyProperty, bool>(2);
                _isHandlerSuspended[property] = true;
            }
            else
            {
                _isHandlerSuspended?.Remove(property);
            }
        }

        private void SetValueNoCallback(DependencyProperty property, object value)
        {
            SetIsHandlerSuspended(property, true);
            try
            {
                SetCurrentValue(property, value);
            }
            finally
            {
                SetIsHandlerSuspended(property, false);
            }
        }

        private bool IsHandlerSuspended(DependencyProperty property)
        {
            return _isHandlerSuspended != null && _isHandlerSuspended.ContainsKey(property);
        }

        // Xoá CheckNull(): ném Exception() không thông điệp — xem OnApplyTemplate.

        private void ButtonConfirm_OnClick(object sender, RoutedEventArgs e)
        {
            // Sửa: Ghép lại ngày và giờ đang hiển thị ngay trước khi xác nhận để lưu đúng giờ, phút, giây.
            UpdateDisplayTime();
            SelectedDateTime = DisplayDateTime;
            Confirmed?.Invoke();
        }

        private void InitCalendarAndClock()
        {
            _clock = new ListClock
            {
                BorderThickness = new Thickness(),
                Background = Brushes.Transparent
            };
            //TitleElement.SetBackground(_clock, Brushes.Transparent);
            _clock.DisplayTimeChanged += Clock_DisplayTimeChanged;

            _calendar = new Calendar
            {
                BorderThickness = new Thickness(),
                Background = Brushes.Transparent,
                Focusable = false
            };
            //TitleElement.SetBackground(_calendar, Brushes.Transparent);
            _calendar.SelectedDatesChanged += Calendar_SelectedDatesChanged;
            // Thêm mới: Calendar gốc không tự nhận style của thư viện nên cần gán để lịch đổi màu theo Sáng/Tối.
            _calendar.SetResourceReference(StyleProperty, "DefaultCalendarStyle");
            _calendar.SetCurrentValue(LanguageProperty, System.Windows.Markup.XmlLanguage.GetLanguage("vi-VN"));
            _calendar.FirstDayOfWeek = DayOfWeek.Monday;
        }

        /// <summary>Đưa lịch và đồng hồ về giá trị ngày giờ được chọn.</summary>
        private void SyncCalendar(DateTime? value)
        {
            // Thêm mới: Tránh vòng lặp sự kiện khi người dùng xác nhận lại đúng giá trị đang hiển thị.
            if (_calendar == null || _clock == null) return;
            if (!value.HasValue)
            {
                _calendar.SetCurrentValue(System.Windows.Controls.Calendar.SelectedDateProperty, null);
                return;
            }
            DateTime v = value.Value;
            if (_calendar.SelectedDate != v.Date || _clock.SelectedTime != v)
            {
                SetValueNoCallback(DisplayDateTimeProperty, v);
                _clock.SetCurrentValue(ClockBase.SelectedTimeProperty, (DateTime?)v);
                _calendar.SetCurrentValue(System.Windows.Controls.Calendar.SelectedDateProperty, (DateTime?)v.Date);
                _calendar.SetCurrentValue(System.Windows.Controls.Calendar.DisplayDateProperty, v);
            }
        }

        private void Calendar_SelectedDatesChanged(object? sender, SelectionChangedEventArgs e)
        {
            Mouse.Capture(null);
            UpdateDisplayTime();
        }

        private void Clock_DisplayTimeChanged(object? sender, FunctionEventArgs<DateTime> e) => UpdateDisplayTime();

        private void UpdateDisplayTime()
        {
            if (_calendar.SelectedDate != null)
            {
                var date = _calendar.SelectedDate.Value;
                // Sửa: Ưu tiên giá trị đang chọn trong danh sách đồng hồ.
                var time = _clock.GetCurrentListTime();

                var result = new DateTime(date.Year, date.Month, date.Day, time.Hour, time.Minute, time.Second);
                SetValueNoCallback(DisplayDateTimeProperty, result);
            }
        }

        #endregion
    }
}
