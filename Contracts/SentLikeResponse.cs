namespace DatingWebAPI.Contracts
{
    public class SentLikeResponse
    {
        public Guid AccountId { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public DateTimeOffset LikedAtUtc { get; set; }
    }
}
