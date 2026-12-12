using System.ComponentModel.DataAnnotations;
using DatingWebAPI.Models;

namespace DatingWebAPI.Contracts
{
    public class UpdateProfileRequest
    {
        [StringLength(1000)]
        public string? Bio { get; set; }

        [StringLength(100)]
        public string? Career { get; set; }
        [System.ComponentModel.DataAnnotations.StringLength(40)] public string? DatingIntention { get; set; }
        public List<ProfilePromptAnswer> Prompts { get; set; } = new();

        [EnumDataType(typeof(Gender))]
        public Gender? Gender { get; set; }

        [Range(18, 120)]
        public int? PreferredMinAge { get; set; }

        [Range(18, 120)]
        public int? PreferredMaxAge { get; set; }

        public double? MaxDistanceKm { get; set; }

        public bool IsDiscoveryPaused { get; set; } = true;

        [Range(-90.0, 90.0)]
        public double? Latitude { get; set; }

        [Range(-180.0, 180.0)]
        public double? Longitude { get; set; }

        public List<Gender> GenderPreferences { get; set; } = new List<Gender>();


        public List<Guid> InterestIds { get; set; } = new List<Guid>();


    }
}
