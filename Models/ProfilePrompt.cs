using System.ComponentModel.DataAnnotations;
namespace DatingWebAPI.Models
{
    public class ProfilePrompt
    {
        public Guid AccountId { get; set; }
        public Profile Profile { get; set; } = null!;
        [MaxLength(120)] public string Question { get; set; } = string.Empty;
        [MaxLength(300)] public string Answer { get; set; } = string.Empty;
        public int SortOrder { get; set; }
    }
}
