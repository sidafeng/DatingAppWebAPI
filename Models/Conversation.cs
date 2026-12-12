using System.ComponentModel.DataAnnotations;

namespace DatingWebAPI.Models
{
    public class Conversation
    {
        [Key]
        public Guid ConversationId { get; set; } = Guid.NewGuid();

        public Guid? MatchId { get; set; }

        public Match? Match { get; set; }

        public Guid? Account1Id { get; set; }

        public Account? Account1 { get; set; }

        public Guid? Account2Id { get; set; }

        public Account? Account2 { get; set; }

        public DateTimeOffset CreatedAtUtc { get; set; }
            = DateTimeOffset.UtcNow;
    }
}
