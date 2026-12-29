// Thêm mới: Thực thể kinh nghiệm làm việc nhân sự ánh xạ bảng [WorkHistory].
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.HRM;

namespace DTO.HRM
{
    [SqlTable("WorkHistory", Schema = "dbo")]
    public sealed class En_WorkHistory : In_WorkHistory
    {
        [SqlKey]
        [SqlIdentity]
        public int IsOnly { get; set; }
        public string IdEmployee { get; set; } = string.Empty;
        public string? Postition { get; set; }
        public string? CompaynyName { get; set; }
        public string? JobDescription { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }
    }
}
