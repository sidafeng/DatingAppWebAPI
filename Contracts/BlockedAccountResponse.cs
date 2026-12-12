namespace DatingWebAPI.Contracts
{
    public class BlockedAccountResponse
    {
        public Guid AccountId { get; set; }

        public string FirstName { get; set; } = string.Empty;

        public DateTimeOffset BlockedAtUtc { get; set; }
    }
}
