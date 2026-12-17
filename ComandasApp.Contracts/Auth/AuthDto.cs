namespace ComandasApp.Contracts.Auth
{
    public class StaffUserDto
    {
        public Guid Id { get; set; }
        public string Name { get; set; } = string.Empty;
        public string Role { get; set; } = string.Empty;
        public string RoleLabel { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }

    public class LoginPinRequestDto
    {
        public string Pin { get; set; } = string.Empty;
        public Guid? StaffId { get; set; }
    }

    public class LoginResponseDto
    {
        public string Token { get; set; } = string.Empty;
        public DateTime ExpiresAt { get; set; }
        public StaffUserDto User { get; set; } = new();
    }

    public class CreateStaffRequestDto
    {
        public string Name { get; set; } = string.Empty;
        public string Role { get; set; } = "Waiter";
        public string Pin { get; set; } = string.Empty;
    }
}
