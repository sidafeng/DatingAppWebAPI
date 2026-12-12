using System.ComponentModel.DataAnnotations;

namespace DatingWebAPI.Contracts
{
    public class MarkConversationReadRequest
    {
        [Required]
        [MinLength(1)]
        [MaxLength(50)]
        public List<Guid> MessageIds { get; set; } = new();
    }
}
