namespace Contellation.Custom.Controls
{
    // Thêm mới (Scheduletimeline dễ dùng hơn): trước đây bấm vào công việc chỉ mở popup, ứng dụng không biết công việc nào được bấm.
    /// <summary>Dữ liệu sự kiện <see cref="Scheduletimeline.JobClick"/>.</summary>
    public class TimelinerJobEventArgs : RoutedEventArgs
    {
        public TimelinerJobEventArgs(RoutedEvent routedEvent, object source, TimelinerJob job, TimelinerItem? item) : base(routedEvent, source)
        {
            Job = job;
            Item = item;
        }

        /// <summary>Công việc được bấm.</summary>
        public TimelinerJob Job { get; }

        /// <summary>Luồng (dòng) chứa công việc.</summary>
        public TimelinerItem? Item { get; }

        /// <summary>Đặt true để không mở popup mặc định.</summary>
        public bool SuppressPopup { get; set; }
    }
}
