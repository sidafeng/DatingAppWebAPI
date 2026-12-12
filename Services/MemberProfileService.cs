using DatingWebAPI.Contracts;
using DatingWebAPI.Data;
using DatingWebAPI.Models;
using Microsoft.EntityFrameworkCore;
namespace DatingWebAPI.Services
{
    public class MemberProfileService
    {
        private readonly AccountContext _context;
        private readonly ProfilePhotoService _photos;
        public MemberProfileService(AccountContext context, ProfilePhotoService photos) { _context = context; _photos = photos; }
        public async Task<MemberProfileResponse?> GetAsync(string identity, Guid? targetId, CancellationToken ct)
        {
            if (!targetId.HasValue) targetId = await _context.Accounts.Where(a => a.IdentityProviderUserId == identity).Select(a => (Guid?)a.AccountId).SingleOrDefaultAsync(ct);
            if (!targetId.HasValue || !await _photos.CanViewAsync(identity, targetId.Value, ct)) return null;
            var account = await _context.Accounts.AsNoTracking().Where(a => a.AccountId == targetId.Value && !a.IsAdmin).Select(a => new { a.FirstName, a.DateOfBirth }).SingleOrDefaultAsync(ct);
            if (account is null) return null;
            var result = await _context.Profiles.AsNoTracking().Where(p => p.AccountId == targetId.Value).Select(p => new MemberProfileResponse
            {
                AccountId = p.AccountId, Bio = p.Bio, Career = p.Career, DatingIntention = p.DatingIntention,
                Gender = p.Gender == Gender.Male ? "Male" : p.Gender == Gender.Female ? "Female" : null,
                Interests = p.ProfileInterests.OrderBy(i => i.Interest.Name).Select(i => new InterestResponse { InterestId = i.InterestId, Name = i.Interest.Name }).ToList(),
                Prompts = p.Prompts.OrderBy(a => a.SortOrder).Select(a => new ProfilePromptAnswer { Question = a.Question, Answer = a.Answer }).ToList()
            }).SingleOrDefaultAsync(ct) ?? new MemberProfileResponse { AccountId = targetId.Value };
            var today = DateOnly.FromDateTime(DateTime.UtcNow);
            int age = today.Year - account.DateOfBirth.Year;
            if (today.Month < account.DateOfBirth.Month || (today.Month == account.DateOfBirth.Month && today.Day < account.DateOfBirth.Day)) age--;
            result.Age = age; result.FirstName = account.FirstName;
            result.Photos = await _photos.GetGalleryAsync(identity, targetId.Value, ct) ?? new();
            return result;
        }
    }
}
