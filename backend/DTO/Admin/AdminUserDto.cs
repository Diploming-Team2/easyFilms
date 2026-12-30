namespace backend.DTO.Admin
{
    public class AdminUserDto
    {
        public Guid Id { get; set; }
        public string? UserName { get; set; }
        public string? DisplayName { get; set; }
        public string Email { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public DateTime AddedAt { get; set; }
        public bool IsBlocked { get; set; }
    }
}
