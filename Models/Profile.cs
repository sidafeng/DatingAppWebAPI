
using System.ComponentModel.DataAnnotations;
using NetTopologySuite.Geometries;

namespace DatingWebAPI.Models
{
    public class Profile
    {
        [Key]
        public Guid AccountId { get; set; }
        public Account Account { get; set; } = null!;
        [MaxLength(1000)]
        public string? Bio { get; set; }

        [MaxLength(100)]
        public string? Career { get; set; }

        [MaxLength(40)] public string? DatingIntention { get; set; }
        public ICollection<ProfilePrompt> Prompts { get; set; } = new List<ProfilePrompt>();

        public int? PreferredMinAge { get; set; }
        public int? PreferredMaxAge { get; set; }
        public double? MaxDistanceKm { get; set; }

        public bool IsDiscoveryPaused { get; set; } = true;

        public ICollection<ProfileInterest> ProfileInterests { get; set; } = new List<ProfileInterest>();

        public double? Latitude { get; set; }

        public double? Longitude { get; set; }

        public Point? Location { get; set; }

        public ICollection<ProfilePhoto> Photos { get; set; } = new List<ProfilePhoto>();

        public Gender? Gender { get; set; }

        public ICollection<ProfileGenderPreference> GenderPreferences { get; set; } = new List<ProfileGenderPreference>();

    }
}
