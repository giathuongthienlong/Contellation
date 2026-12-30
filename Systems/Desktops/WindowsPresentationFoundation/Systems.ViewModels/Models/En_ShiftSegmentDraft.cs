// Thêm mới: Thực thể dòng nhập liệu khung giờ ca gãy trên màn hình 03.1 Cấu hình Ca làm việc.
using Contellation.General;
using Systems.Interfaces;

namespace Systems.ViewModels.Models
{
    /// <summary>
    /// Dòng khung giờ soạn thảo khi tạo ca làm việc (Hành chính, Part-time, Ca gãy).
    /// </summary>
    public sealed class En_ShiftSegmentDraft : OnChanged, In_ShiftSegmentDraft
    {
        private byte _segmentOrder = 1;
        private string _startTimeText = "08:00";
        private string _endTimeText = "12:00";
        private bool _isOvernight;

        public byte SegmentOrder { get => _segmentOrder; set => SetProperty(ref _segmentOrder, value); }
        public string StartTimeText { get => _startTimeText; set => SetProperty(ref _startTimeText, value); }
        public string EndTimeText { get => _endTimeText; set => SetProperty(ref _endTimeText, value); }
        public bool IsOvernight { get => _isOvernight; set => SetProperty(ref _isOvernight, value); }
    }
}
