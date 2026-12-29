// Thêm mới: Interface kinh nghiệm làm việc nhân sự ánh xạ bảng [WorkHistory].
namespace DTO.Interfaces.HRM
{
    public interface In_WorkHistory
    {
        int IsOnly { get; set; }
        string IdEmployee { get; set; }
        string? Postition { get; set; }
        string? CompaynyName { get; set; }
        string? JobDescription { get; set; }
        DateTime? StartDate { get; set; }
        DateTime? EndDate { get; set; }
    }
}
