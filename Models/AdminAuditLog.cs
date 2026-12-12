using System.ComponentModel.DataAnnotations;
namespace DatingWebAPI.Models
{
    public class AdminAuditLog
    {
        public Guid AdminAuditLogId { get; set; } = Guid.NewGuid();
        public Guid ActorAccountId { get; set; }
        public Guid TargetAccountId { get; set; }
        [Required, MaxLength(80)] public string Action { get; set; } = string.Empty;
        public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
    }
}
