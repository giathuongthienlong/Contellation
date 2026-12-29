// Thêm mới: Lớp cơ sở trừu tượng cho mọi thực thể SQL (chứa Id, CreateTime, UpdateTime, UpdateBy, IsDeleted) để không lặp trường.
using Contellation.General.Interfaces.Server;
using DTO.Interfaces.Base;

namespace DTO.Abstract
{
    public abstract class En_AuditableEntity<TKey> : In_AuditableEntity<TKey>
    {
        [SqlKey]
        public virtual TKey Id { get; set; } = default!;

        public DateTime CreateTime { get; set; } = DateTime.Now;
        public DateTime? UpdateTime { get; set; }
        public string? UpdateBy { get; set; }

        [SqlSoftDeleteColumn]
        public bool IsDeleted { get; set; }
    }
}
