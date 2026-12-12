using System.ComponentModel.DataAnnotations;
namespace DatingWebAPI.Contracts
{
    public class AdminResetPasswordRequest
    {
        [Required, StringLength(128, MinimumLength = 8)]
        public string NewPassword { get; set; } = string.Empty;
    }
}
