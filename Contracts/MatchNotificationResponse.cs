namespace DatingWebAPI.Contracts
{
    public class MatchNotificationResponse
    {
        public int UnreadCount { get; set; }
        public Guid? LatestNotificationId { get; set; }
        public string? LatestFirstName { get; set; }
    }
}
