namespace DatingWebAPI.Models
{
    public enum ActivityKind { SentLike = 1, Match = 2, Message = 3 }
    public class ActivityEntry
    {
        public Guid ActivityEntryId { get; set; } = Guid.NewGuid();
        public Guid AccountId { get; set; }
        public Account Account { get; set; } = null!;
        public Guid RelatedAccountId { get; set; }
        public Account RelatedAccount { get; set; } = null!;
        public ActivityKind Kind { get; set; }
        public Guid SourceId { get; set; }
        public Guid? MatchId { get; set; }
        public Guid? ConversationId { get; set; }
        public DateTimeOffset OccurredAtUtc { get; set; } = DateTimeOffset.UtcNow;
    }
}
