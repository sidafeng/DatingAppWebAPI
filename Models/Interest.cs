using System.ComponentModel.DataAnnotations;


namespace DatingWebAPI.Models
{ 

    public class Interest
    {
        [Key]
        public Guid InterestId { get; set; } = Guid.NewGuid();

        [Required]
        [MaxLength(100)]
        public string Name { get; set; } = string.Empty;

        public ICollection<ProfileInterest> ProfileInterests { get; set; } = new List<ProfileInterest>();

    }
}
