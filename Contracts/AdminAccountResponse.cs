namespace DatingWebAPI.Contracts
{
    public class AdminAccountResponse
    {
        public Guid AccountId { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public string LastName { get; set; } = string.Empty;
        public string? MiddleInitial { get; set; }
        public string Email { get; set; } = string.Empty;
        public string? PhoneNumber { get; set; }
        public DateOnly DateOfBirth { get; set; }
        public DateTimeOffset CreatedAtUtc { get; set; }
        public bool IsAdmin { get; set; }
        public MyProfileResponse? Profile { get; set; }
    }
}
