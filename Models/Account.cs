
using System.ComponentModel.DataAnnotations;

namespace DatingWebAPI.Models
{
    public class Account
    {
        [Key]
        public Guid AccountId { get; set; } = Guid.NewGuid();
        [MaxLength(200)]
        public required string IdentityProviderUserId { get; set; }
        [MaxLength(100)]
        public required string FirstName { get; set; }
        [MaxLength(100)]
        public required string LastName { get; set; }
        [MaxLength(1)]
        public string? MiddleInitial { get; set; }


        [MaxLength(254)]
        public required string Email { get; set; }

        [MaxLength(254)]
        public required string NormalizedEmail { get; set; }

        public string? PasswordHash { get; set; }

        public bool IsAdmin { get; set; }
        public int TokenVersion { get; set; }


        [MaxLength(30)]
        public string? PhoneNumber { get; set; }
        public DateOnly DateOfBirth { get; set; }

        public DateTimeOffset CreatedAtUtc { get; set; } = DateTimeOffset.UtcNow;


    }
}
