using System.ComponentModel.DataAnnotations;

namespace DatingWebAPI.Models
{
    public class Message
    {
        [Key]
        public Guid MessageId { get; set; } = Guid.NewGuid();

        public Guid ConversationId { get; set; }

        public Conversation Conversation { get; set; } = null!;

        public Guid SenderAccountId { get; set; }

        public Account SenderAccount { get; set; } = null!;

        [Required(AllowEmptyStrings = true)]
        [MaxLength(5000)]
        public string Content { get; set; } = string.Empty;

        public DateTimeOffset? ReadAtUtc { get; set; }

        public DateTimeOffset SentAtUtc { get; set; }
            = DateTimeOffset.UtcNow;
    }
}
