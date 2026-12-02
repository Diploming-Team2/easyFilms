namespace backend.DTO.Admin
{
    public class UserListDto
    {
        public List<AdminUserDto> Items { get; set; } = new List<AdminUserDto>();
        public int TotalCount { get; set; }
    }
}
