using System.ComponentModel.DataAnnotations;
namespace DatingWebAPI.Contracts
{
    public class ProfilePromptAnswer
    {
        [Required, StringLength(120)] public string Question { get; set; } = string.Empty;
        [Required, StringLength(300)] public string Answer { get; set; } = string.Empty;
    }
    public class ProfilePhotoSummary
    {
        public Guid PhotoId { get; set; }
        public bool IsPrimary { get; set; }
        public int SortOrder { get; set; }
        public bool HasUploadedImage { get; set; }
    }
    public class PhotoOrderRequest
    {
        public List<Guid> PhotoIds { get; set; } = new();
    }
    public class MemberProfileResponse
    {
        public Guid AccountId { get; set; }
        public string FirstName { get; set; } = string.Empty;
        public int Age { get; set; }
        public string? Gender { get; set; }
        public string? Bio { get; set; }
        public string? Career { get; set; }
        public string? DatingIntention { get; set; }
        public List<InterestResponse> Interests { get; set; } = new();
        public List<ProfilePromptAnswer> Prompts { get; set; } = new();
        public List<ProfilePhotoSummary> Photos { get; set; } = new();
    }
}
