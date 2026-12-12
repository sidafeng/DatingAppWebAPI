namespace DatingWebAPI.Models
{
    public class AccountBlock
    {
        public Guid BlockerAccountId { get; set; }

        public Account BlockerAccount { get; set; } = null!;

        public Guid BlockedAccountId { get; set; }

        public Account BlockedAccount { get; set; } = null!;

        public DateTimeOffset CreatedAtUtc { get; set; }
            = DateTimeOffset.UtcNow;
    }
}
