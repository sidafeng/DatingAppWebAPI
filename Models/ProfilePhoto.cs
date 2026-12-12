using System.ComponentModel.DataAnnotations;

namespace DatingWebAPI.Models
{
    public class ProfilePhoto
    {
        [Key]
        public Guid ProfilePhotoId { get; set; } = Guid.NewGuid();

        public Guid AccountId { get; set; }

        public Profile Profile { get; set; } = null!;

        [Required]
        [MaxLength(1024)]
        public string StorageKey { get; set; } = string.Empty;

        public int SortOrder { get; set; }

        public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;

        public bool IsPrimary { get; set; }

        [MaxLength(5242880)]
        public byte[]? ImageData { get; set; }

        [MaxLength(32)]
        public string? ContentType { get; set; }



    }
}
