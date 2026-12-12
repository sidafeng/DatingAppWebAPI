using DatingWebAPI.Models;

namespace DatingWebAPI.Contracts
{
    public class MyProfileResponse
    {
        public Guid AccountId { get; set; }

        public string? Bio { get; set; }

        public string? Career { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(40)] public string? DatingIntention { get; set; }
        public List<ProfilePromptAnswer> Prompts { get; set; } = new();

        public Gender? Gender { get; set; }

        public int? PreferredMinAge { get; set; }

        public int? PreferredMaxAge { get; set; }

        public double? MaxDistanceKm { get; set; }

        public bool IsDiscoveryPaused { get; set; }

        public double? Latitude { get; set; }

        public double? Longitude { get; set; }

        public List<Gender> GenderPreferences { get; set; } = new List<Gender>();
       

        public List<Guid> InterestIds { get; set; } = new List<Guid>();
         

    }
}
