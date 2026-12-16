namespace backend.DTO.Auth
{
    public class GoogleLoginDto
    {
        public string Code { get; set; } = string.Empty;
        public bool RememberMe { get; set; }
    }
}
