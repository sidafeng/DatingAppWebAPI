namespace DatingWebAPI.Contracts
{
    public class ConversationResponse
    {
        public Guid ConversationId { get; set; }

        public Guid? OtherAccountId { get; set; }

        public string? OtherFirstName { get; set; }

        public bool CanSendMessages { get; set; }

        public int UnreadCount { get; set; }

        public MessageResponse? LastMessage { get; set; }

        public DateTimeOffset CreatedAtUtc { get; set; }
    }
}
