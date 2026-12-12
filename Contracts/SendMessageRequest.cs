using System.ComponentModel.DataAnnotations;

namespace DatingWebAPI.Contracts
{
    public class SendMessageRequest
    {
        [Required(AllowEmptyStrings = true)]
        [MaxLength(5000)]
        public string Content { get; set; } = string.Empty;
    }
}
