using System.ComponentModel.DataAnnotations;


namespace DatingWebAPI.Models
{
    public class ProfileInterest
    {
        public Guid AccountId { get; set; }

        public Profile Profile { get; set; } = null!;

        public Guid InterestId { get; set; }

        public Interest Interest { get; set; } = null!;



    }
}
