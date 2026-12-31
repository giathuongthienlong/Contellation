using System.Diagnostics.CodeAnalysis;
using System.Windows.Controls;

namespace Contellation.Custom.Controls
{
    [TemplatePart(Name = ElementHourList, Type = typeof(ListBox))]
    [TemplatePart(Name = ElementMinuteList, Type = typeof(ListBox))]
    [TemplatePart(Name = ElementSecondList, Type = typeof(ListBox))]
    public class ListClock : ClockBase
    {
        /// <summary>
        /// Dùng style mặc định của chính <see cref="ListClock"/> (Themes/Generic.xaml) thay vì style của lớp cha.
        /// </summary>
        static ListClock()
        {
            DefaultStyleKeyProperty.OverrideMetadata(typeof(ListClock), new FrameworkPropertyMetadata(typeof(ListClock)));
        }

        private ListBox _hourList = null!;
        private const string ElementHourList = "PART_HourList";

        private ListBox _minuteList = null!;
        private const string ElementMinuteList = "PART_MinuteList";

        private ListBox _secondList = null!;
        private const string ElementSecondList = "PART_SecondList";


        public override void OnClockOpened() => ScrollIntoView();

        public override void OnApplyTemplate()
        {
            AppliedTemplate = false;
            if (ButtonConfirm != null)
            {
                ButtonConfirm.Click -= ButtonConfirm_OnClick;
            }

            if (_hourList != null)
            {
                _hourList.SelectionChanged -= HourList_SelectionChanged;
            }

            if (_minuteList != null)
            {
                _minuteList.SelectionChanged -= MinuteList_SelectionChanged;
            }

            if (_secondList != null)
            {
                _secondList.SelectionChanged -= SecondList_SelectionChanged;
            }

            base.OnApplyTemplate();

            _hourList = GetTemplateChild(ElementHourList) as ListBox;
            if (_hourList != null)
            {
                CreateItemsSource(_hourList, 24);
                _hourList.SelectionChanged += HourList_SelectionChanged;
            }

            _minuteList = GetTemplateChild(ElementMinuteList) as ListBox;
            if (_minuteList != null)
            {
                CreateItemsSource(_minuteList, 60);
                _minuteList.SelectionChanged += MinuteList_SelectionChanged;
            }

            _secondList = GetTemplateChild(ElementSecondList) as ListBox;
            if (_secondList != null)
            {
                CreateItemsSource(_secondList, 60);
                _secondList.SelectionChanged += SecondList_SelectionChanged;
            }

            ButtonConfirm = GetTemplateChild(ElementButtonConfirm) as Button;

            if (ButtonConfirm != null)
            {
                ButtonConfirm.Click += ButtonConfirm_OnClick;
            }

            AppliedTemplate = true;
            // Thêm mới: Nhận thêm sự kiện thay đổi lựa chọn từ các danh sách con, kể cả khi sự kiện đã được xử lý.
            RemoveHandler(System.Windows.Controls.Primitives.Selector.SelectionChangedEvent, new SelectionChangedEventHandler(ClockLists_SelectionChanged));
            AddHandler(System.Windows.Controls.Primitives.Selector.SelectionChangedEvent, new SelectionChangedEventHandler(ClockLists_SelectionChanged), true);
            if (SelectedTime.HasValue)
            {
                Update(SelectedTime.Value);
            }
            else
            {
                DisplayTime = DateTime.Now;
                Update(DisplayTime);
            }
        }

        /// <summary>
        /// renew
        /// </summary>
        /// <param name="time"></param>
        internal override void Update(DateTime time)
        {
            if (!AppliedTemplate) return;

            var h = time.Hour;
            var m = time.Minute;
            var s = time.Second;

            _hourList.SelectedIndex = h;
            _minuteList.SelectedIndex = m;
            _secondList.SelectedIndex = s;

            ScrollIntoView();

            DisplayTime = time;
        }

        /// <summary>Cập nhật thời gian khi người dùng chọn giờ, phút hoặc giây.</summary>
        private void ClockLists_SelectionChanged(object sender, SelectionChangedEventArgs e)
        {
            // Thêm mới: Chỉ cập nhật sau khi template đã sẵn sàng.
            if (AppliedTemplate && (ReferenceEquals(e.OriginalSource, _hourList) || ReferenceEquals(e.OriginalSource, _minuteList) || ReferenceEquals(e.OriginalSource, _secondList)))
            {
                DateTime current = GetCurrentListTime();
                if (DisplayTime != current)
                    DisplayTime = current;
            }
        }

        private void HourList_SelectionChanged(object sender, SelectionChangedEventArgs e) => Update();

        private void MinuteList_SelectionChanged(object sender, SelectionChangedEventArgs e) => Update();

        private void SecondList_SelectionChanged(object sender, SelectionChangedEventArgs e) => Update();

        private void CreateItemsSource(ItemsControl selector, int count)
        {
            var list = new List<string>();
            for (var i = 0; i < count; i++)
            {
                list.Add(i.ToString("#00"));
            }

            selector.ItemsSource = list;
        }

        /// <summary>Lấy trực tiếp giờ, phút, giây đang được chọn trong các danh sách.</summary>
        internal DateTime GetCurrentListTime()
        {
            // Thêm mới: Đọc giá trị hiển thị thực tế để khi xác nhận không mất giờ người dùng vừa chọn.
            if (AppliedTemplate && _hourList != null && _minuteList != null && _secondList != null &&
                _hourList.SelectedIndex is >= 0 and < 24 &&
                _minuteList.SelectedIndex is >= 0 and < 60 &&
                _secondList.SelectedIndex is >= 0 and < 60)
            {
                DateTime d = DisplayTime;
                return new DateTime(d.Year, d.Month, d.Day, _hourList.SelectedIndex, _minuteList.SelectedIndex, _secondList.SelectedIndex, d.Kind);
            }
            return DisplayTime;
        }

        [SuppressMessage("ReSharper", "MergeIntoPattern")]
        private void Update()
        {
            if (_hourList.SelectedIndex >= 0 && _hourList.SelectedIndex < 24 && _minuteList.SelectedIndex >= 0 && _minuteList.SelectedIndex < 60 &&
                _secondList.SelectedIndex >= 0 && _secondList.SelectedIndex < 60)
            {
                var now = DateTime.Now;
                DisplayTime = new DateTime(now.Year, now.Month, now.Day, _hourList.SelectedIndex, _minuteList.SelectedIndex, _secondList.SelectedIndex);
            }
        }

        private void ScrollIntoView()
        {
            _hourList.ScrollIntoView(_hourList.SelectedItem);
            _minuteList.ScrollIntoView(_minuteList.SelectedItem);
            _secondList.ScrollIntoView(_secondList.SelectedItem);
        }
    }
}
