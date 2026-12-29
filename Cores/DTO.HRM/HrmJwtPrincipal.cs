namespace DTO.HRM
{
    public sealed class HrmJwtPrincipal
    {
        public Guid UserId { get; set; }
        public string Username { get; set; } = string.Empty;
        public string? EmployeeId { get; set; }
        public List<string> Roles { get; set; } = new();
        public DateTime ExpiresAtUtc { get; set; }
    }
}
