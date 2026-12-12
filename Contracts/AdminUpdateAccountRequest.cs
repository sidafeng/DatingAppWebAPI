using System.ComponentModel.DataAnnotations;
namespace DatingWebAPI.Contracts
{
    public class AdminUpdateAccountRequest
    {
        [Required, StringLength(100)] public string FirstName { get; set; } = string.Empty;
        [Required, StringLength(100)] public string LastName { get; set; } = string.Empty;
        [StringLength(1)] public string? MiddleInitial { get; set; }
        [Required, EmailAddress, StringLength(254)] public string Email { get; set; } = string.Empty;
        [Phone, StringLength(30)] public string? PhoneNumber { get; set; }
        [Required] public DateOnly? DateOfBirth { get; set; }
    }
}
