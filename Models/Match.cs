using System.ComponentModel.DataAnnotations;

namespace DatingWebAPI.Models
{
    public class Match
    {
        [Key]
        public Guid MatchId { get; set; } = Guid.NewGuid();

        public Guid Account1Id { get; set; }

        public Account Account1 { get; set; } = null!;

        public Guid Account2Id { get; set; }

        public Account Account2 { get; set; } = null!;

        public DateTimeOffset CreatedAtUtc { get; set; }
            = DateTimeOffset.UtcNow;

        public DateTimeOffset? NotificationCreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
        public Guid NotificationId { get; set; } = Guid.NewGuid();
        public bool Account1HasSeen { get; set; }
        public bool Account2HasSeen { get; set; }

        public DateTimeOffset? EndedAtUtc { get; set; }
    }
}
