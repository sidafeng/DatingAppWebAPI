namespace DatingWebAPI.Contracts
{
    public class ActivityResponse
    {
        public Guid ActivityId { get; set; }
        public string Kind { get; set; } = string.Empty;
        public string? FirstName { get; set; }
        public Guid RelatedAccountId { get; set; }
        public Guid? NotificationId { get; set; }
        public Guid? MatchId { get; set; }
        public Guid? ConversationId { get; set; }
        public DateTimeOffset OccurredAtUtc { get; set; }
        public bool CanViewProfile { get; set; }
        public bool CanSendMessages { get; set; }
    }
}
