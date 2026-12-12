using DatingWebAPI.Data;
using DatingWebAPI.Contracts;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using DatingWebAPI.Models;
using NetTopologySuite.Geometries;

namespace DatingWebAPI.Services
{
    public class ProfileService
    {

        private readonly AccountContext _context;

        public ProfileService(AccountContext context)
        {
            _context = context;
        }

        public async Task<MyProfileResponse?> GetMyProfileAsync(string identityProviderUserId, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(identityProviderUserId);

            return await _context.Profiles
                .AsNoTracking()
                .Where(profile => profile.Account.IdentityProviderUserId == identityProviderUserId)
                .Select(profile => new MyProfileResponse
                    {
                        AccountId = profile.AccountId,
                        Bio = profile.Bio,
                        Career = profile.Career,
                        DatingIntention = profile.DatingIntention,
                        Prompts = profile.Prompts.OrderBy(p => p.SortOrder).Select(p => new ProfilePromptAnswer { Question = p.Question, Answer = p.Answer }).ToList(),
                        Gender = profile.Gender,
                        PreferredMinAge = profile.PreferredMinAge,
                        PreferredMaxAge = profile.PreferredMaxAge,
                        MaxDistanceKm = profile.MaxDistanceKm,
                        IsDiscoveryPaused = profile.IsDiscoveryPaused,
                        Latitude = profile.Latitude,
                        Longitude = profile.Longitude,

                        GenderPreferences = profile.GenderPreferences
                            .OrderBy(preference => preference.Gender)
                            .Select(preference => preference.Gender)
                            .ToList(),

                        InterestIds = profile.ProfileInterests
                            .OrderBy(selection => selection.InterestId)
                            .Select(selection => selection.InterestId)
                            .ToList()
                    })
                .SingleOrDefaultAsync(cancellationToken);
        }

        public async Task UseDemoPhotoAsync(string identityProviderUserId, CancellationToken cancellationToken = default)
        {
            if (await _context.Accounts.AnyAsync(account => account.IdentityProviderUserId == identityProviderUserId && account.IsAdmin, cancellationToken))
                throw new ValidationException("The administrator does not have a dating profile.");
            Guid? accountId = await _context.Accounts
                .Where(account => account.IdentityProviderUserId == identityProviderUserId)
                .Select(account => (Guid?)account.AccountId).SingleOrDefaultAsync(cancellationToken);
            if (accountId is null) throw new KeyNotFoundException("Your account was not found.");
            if (await _context.ProfilePhotos.AnyAsync(photo => photo.AccountId == accountId.Value && photo.IsPrimary, cancellationToken)) return;
            var profile = await _context.Profiles.SingleOrDefaultAsync(profile => profile.AccountId == accountId.Value, cancellationToken);
            if (profile is null)
            {
                profile = new Profile { AccountId = accountId.Value, IsDiscoveryPaused = true };
                _context.Profiles.Add(profile);
            }
            _context.ProfilePhotos.Add(new ProfilePhoto
            {
                AccountId = accountId.Value, Profile = profile,
                StorageKey = "demo/dotnet_bot.png", IsPrimary = true
            });
            await _context.SaveChangesAsync(cancellationToken);
        }

        private static void ValidateProfileRequest(UpdateProfileRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            Validator.ValidateObject(request, new ValidationContext(request), validateAllProperties: true);
            if (!string.IsNullOrWhiteSpace(request.DatingIntention) && !ProfileOptions.DatingIntentions.Contains(request.DatingIntention))
                throw new ValidationException("Select a valid dating intention.");
            if (request.Prompts is null || request.Prompts.Count > 3) throw new ValidationException("Choose up to three profile prompts.");
            foreach (var prompt in request.Prompts)
            {
                if (prompt is null) throw new ValidationException("Prompt answers must not be null.");
                Validator.ValidateObject(prompt, new ValidationContext(prompt), true);
                if (!ProfileOptions.PromptQuestions.Contains(prompt.Question) || string.IsNullOrWhiteSpace(prompt.Answer))
                    throw new ValidationException("Select a valid question and provide an answer.");
            }
            if (request.Prompts.Select(p => p.Question).Distinct().Count() != request.Prompts.Count)
                throw new ValidationException("Choose each prompt question only once.");

            if (request.PreferredMinAge.HasValue && request.PreferredMaxAge.HasValue && request.PreferredMaxAge.Value < request.PreferredMinAge.Value)
            {
                throw new ValidationException("Maximum preferred age cannot be below minimum preferred age.");

            }

            if (request.Bio?.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries).Length > 200)
                throw new ValidationException("Bio must contain no more than 200 words.");
            if (request.MaxDistanceKm is double distance && (!double.IsFinite(distance) || distance <= 0 || distance > 500))
            {
                throw new ValidationException("Maximum distance must be between 0 and 500 km.");
            }

            if (request.Latitude.HasValue != request.Longitude.HasValue)
            {
                throw new ValidationException("Latitude and longitude must be supplied together.");

            }

            if ((request.Latitude is double latitude && !double.IsFinite(latitude)) || (request.Longitude is double longitude && !double.IsFinite(longitude)))
            {
                throw new ValidationException("Invalid location coordinates.");
            }

            if (request.GenderPreferences is null || request.InterestIds is null)
            {
                throw new ValidationException("Gender preferences and interests must be lists, not null.");

            }

            if (request.GenderPreferences.Any(gender => !Enum.IsDefined(typeof(Gender), gender)))
            {
                throw new ValidationException("Select a valid gender preference.");
            }

            if (request.GenderPreferences.Distinct().Count() != request.GenderPreferences.Count)
            {
                throw new ValidationException("Gender preferences cannot contain duplicates.");
            }

            if (request.InterestIds.Contains(Guid.Empty) || request.InterestIds.Distinct().Count() != request.InterestIds.Count)
            {
                throw new ValidationException("Interest selections must contain valid IDs without duplicates.");
            }


            

            if (!request.IsDiscoveryPaused)
            {
                if (!request.Gender.HasValue
                    || request.GenderPreferences.Count == 0
                    || !request.PreferredMinAge.HasValue
                    || !request.PreferredMaxAge.HasValue
                    || !request.MaxDistanceKm.HasValue
                    || !request.Latitude.HasValue
                    || !request.Longitude.HasValue)
                {
                    throw new ValidationException(
                        "Complete your gender, preferences, and location before enabling discovery.");
                }
            }
        }

        public async Task<MyProfileResponse?> UpdateMyProfileAsync(string identityProviderUserId, UpdateProfileRequest request, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(identityProviderUserId);
            ValidateProfileRequest(request);

            if (await _context.Accounts.AnyAsync(account => account.IdentityProviderUserId == identityProviderUserId && account.IsAdmin, cancellationToken))
                throw new ValidationException("The administrator does not have a dating profile.");
            Guid? accountId = await _context.Accounts
                .Where(account => account.IdentityProviderUserId == identityProviderUserId)
                .Select(account => (Guid?)account.AccountId).SingleOrDefaultAsync(cancellationToken);

            if (accountId is null)
            {
                return null;
            }

            if (!request.IsDiscoveryPaused)
            {
                bool hasPrimaryPhoto = await _context.ProfilePhotos
                    .AnyAsync(
                        photo => photo.AccountId == accountId.Value && photo.IsPrimary,
                        cancellationToken);

                if (!hasPrimaryPhoto)
                {
                    throw new ValidationException(
                        "Add a primary photo before enabling discovery.");
                }
            }

            int existingInterestCount = await _context.Interests.CountAsync(interest => request.InterestIds.Contains(interest.InterestId), cancellationToken);

            if (existingInterestCount != request.InterestIds.Count)
            {
                throw new ValidationException("One or more selected interests are no longer available.");

            }

            var profile = await _context.Profiles
                .Include(profile => profile.Prompts)
                .Include(profile => profile.GenderPreferences)
                .Include(profile => profile.ProfileInterests)
                .SingleOrDefaultAsync(
                    profile => profile.AccountId == accountId.Value,
                    cancellationToken);

            if (profile is null)
            {
                profile = new Profile
                {
                    AccountId = accountId.Value
                };

                _context.Profiles.Add(profile);
            }

            profile.Bio = string.IsNullOrWhiteSpace(request.Bio) ? null : request.Bio.Trim();

            profile.Career = string.IsNullOrWhiteSpace(request.Career) ? null : request.Career.Trim();

            profile.DatingIntention = string.IsNullOrWhiteSpace(request.DatingIntention) ? null : request.DatingIntention;
            _context.ProfilePrompts.RemoveRange(profile.Prompts.Where(p => !request.Prompts.Any(answer => answer.Question == p.Question)).ToList());
            for (int index = 0; index < request.Prompts.Count; index++)
            {
                var answer = request.Prompts[index];
                var prompt = profile.Prompts.SingleOrDefault(p => p.Question == answer.Question);
                if (prompt is null) { prompt = new ProfilePrompt { AccountId = accountId.Value, Question = answer.Question }; profile.Prompts.Add(prompt); }
                prompt.Answer = answer.Answer.Trim(); prompt.SortOrder = index;
            }
            profile.Gender = request.Gender;
            profile.PreferredMinAge = request.PreferredMinAge;
            profile.PreferredMaxAge = request.PreferredMaxAge;
            profile.MaxDistanceKm = request.MaxDistanceKm;
            profile.IsDiscoveryPaused = request.IsDiscoveryPaused;
            profile.Latitude = request.Latitude;
            profile.Longitude = request.Longitude;
            profile.Location = request.Latitude.HasValue && request.Longitude.HasValue
                ? new Point(request.Longitude.Value, request.Latitude.Value)
                {
                    SRID = 4326
                }
                : null;

            var removedPreferences = profile.GenderPreferences
                .Where(preference => !request.GenderPreferences.Contains(preference.Gender)).ToList();



            _context.ProfileGenderPreferences.RemoveRange(removedPreferences);

            foreach (Gender gender in request.GenderPreferences)
            {
                if (!profile.GenderPreferences.Any(preference => preference.Gender == gender))
                {
                    profile.GenderPreferences.Add(new ProfileGenderPreference
                    {
                        AccountId = accountId.Value,
                        Gender = gender
                    });
                }
            }

            var removedInterests = profile.ProfileInterests
                .Where(selection => !request.InterestIds.Contains(selection.InterestId)).ToList();



            _context.ProfileInterests.RemoveRange(removedInterests);

            foreach (Guid interestId in request.InterestIds)
            {
                if (!profile.ProfileInterests.Any(selection => selection.InterestId == interestId))
                {
                    profile.ProfileInterests.Add(new ProfileInterest
                    {
                        AccountId = accountId.Value,
                        InterestId = interestId
                    });
                }
            }

            await _context.SaveChangesAsync(cancellationToken);

            return await GetMyProfileAsync(identityProviderUserId, cancellationToken);
        }

    }
}
