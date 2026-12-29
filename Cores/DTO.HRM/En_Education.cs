// Thêm mới: Thực thể học vấn nhân sự ánh xạ bảng [Education].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;

namespace DTO.HRM
{
    [SqlTable("Education", Schema = "dbo")]
    public sealed class En_Education : In_Education
    {
        [SqlKey]
        [SqlIdentity]
        public int IsOnly { get; set; }
        public string IdEmployee { get; set; } = string.Empty;
        public string? CollegenName { get; set; }
        public string? Major { get; set; }
        public string? DegreeLevel { get; set; }
        public string? Grade { get; set; }
        public short? GraduationYear { get; set; }
    }
}
