// Thêm mới: Giao diện dòng khung giờ ca gãy đang soạn thảo trên màn hình 03.1 Cấu hình Ca làm việc.
namespace Systems.Interfaces
{
    /// <summary>
    /// Dòng nhập liệu khung giờ cho ca làm việc (đặc biệt là Ca gãy nhiều khung giờ).
    /// </summary>
    public interface In_ShiftSegmentDraft
    {
        byte SegmentOrder { get; set; }
        string StartTimeText { get; set; }
        string EndTimeText { get; set; }
        bool IsOvernight { get; set; }
    }
}
