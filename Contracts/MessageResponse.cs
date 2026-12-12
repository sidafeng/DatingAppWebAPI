namespace DatingWebAPI.Contracts
{
    public class MessageResponse
    {
        public Guid MessageId { get; set; }

        public Guid ConversationId { get; set; }

        public Guid SenderAccountId { get; set; }

        public string Content { get; set; } = string.Empty;

        public DateTimeOffset SentAtUtc { get; set; }
    }
}
