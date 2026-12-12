using System.ComponentModel.DataAnnotations;
namespace DatingWebAPI.Services
{
    public static class AccountRules
    {
        public static void ValidateDateOfBirth(DateOnly dateOfBirth)
        {
            DateOnly today = DateOnly.FromDateTime(DateTime.UtcNow);
            if (dateOfBirth > today || dateOfBirth < today.AddYears(-120)) throw new ValidationException("Invalid date of birth.");
            int age = today.Year - dateOfBirth.Year;
            if (today.Month < dateOfBirth.Month || (today.Month == dateOfBirth.Month && today.Day < dateOfBirth.Day)) age--;
            if (age < 18) throw new ValidationException("You must be at least 18 to create an account.");
        }
    }
}
