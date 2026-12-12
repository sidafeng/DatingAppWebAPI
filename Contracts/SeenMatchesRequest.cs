using System.ComponentModel.DataAnnotations;
namespace DatingWebAPI.Contracts
{
    public class SeenMatchesRequest
    {
        [Required, MinLength(1), MaxLength(100)]
        public List<SeenMatch> Matches { get; set; } = new();
    }
    public class SeenMatch
    {
        public Guid MatchId { get; set; }
        public Guid NotificationId { get; set; }
    }
}
