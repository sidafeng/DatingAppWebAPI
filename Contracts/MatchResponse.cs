namespace DatingWebAPI.Contracts
{
    public class MatchResponse
    {
        public Guid NotificationId { get; set; }
        public bool IsNew { get; set; }
        public Guid MatchId { get; set; }

        public Guid OtherAccountId { get; set; }

        public string FirstName { get; set; } = string.Empty;

        public DateTimeOffset MatchedAtUtc { get; set; }
    }
}
