namespace DatingWebAPI.Models
{
    public class ProfileGenderPreference
    {
        public Guid AccountId { get; set; }

        public Profile Profile { get; set; } = null!;

        public Gender Gender { get; set; }

    }
}
