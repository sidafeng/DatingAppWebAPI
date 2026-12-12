namespace DatingWebAPI.Contracts
{
    public class LoginResponse
    {
        public Guid AccountId { get; set; }
        public bool IsAdmin { get; set; }

        public string AccessToken { get; set; } = string.Empty;

        public DateTimeOffset ExpiresAtUtc { get; set; }
    }
}
