// Thêm mới: Interface trình độ học vấn nhân sự ánh xạ bảng [Education].
namespace DTO.Interfaces.HRM
{
    public interface In_Education
    {
        int IsOnly { get; set; }
        string IdEmployee { get; set; }
        string? CollegenName { get; set; }
        string? Major { get; set; }
        string? DegreeLevel { get; set; }
        string? Grade { get; set; }
        short? GraduationYear { get; set; }
    }
}
