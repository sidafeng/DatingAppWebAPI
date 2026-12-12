using DatingWebAPI.Data;
using DatingWebAPI.Models;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using DatingWebAPI.Contracts;

namespace DatingWebAPI.Services
{
    public class DiscoveryService
    {
        private readonly AccountContext _context;

        public DiscoveryService(AccountContext context)
        {
            _context = context;
        }

        public async Task<List<DiscoveryProfileResponse>> GetProfilesAsync(
            string identityProviderUserId,
            int page = 1,
            int pageSize = 20,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(identityProviderUserId);

            if (page < 1 || pageSize < 1 || pageSize > 100)
            {
                throw new ValidationException(
                    "Page must be at least 1, and page size must be between 1 and 100.");
            }

            long offset = ((long)page - 1) * pageSize;

            if (offset > int.MaxValue)
            {
                throw new ValidationException("The requested page is too large.");
            }

            Guid? accountId = await _context.Accounts
                .Where(account =>
                    account.IdentityProviderUserId == identityProviderUserId)
                .Select(account => (Guid?)account.AccountId)
                .SingleOrDefaultAsync(cancellationToken);

            if (accountId is null)
            {
                throw new KeyNotFoundException("Your account was not found.");
            }

            DateOnly today = DateOnly.FromDateTime(DateTime.UtcNow);

            var viewer = await _context.Profiles
                .AsNoTracking()
                .Where(ProfileDiscoveryRules.IsEligible(today))
                .Include(profile => profile.Account)
                .Include(profile => profile.GenderPreferences)
                .Include(profile => profile.ProfileInterests)
                .AsSplitQuery()
                .SingleOrDefaultAsync(
                    profile => profile.AccountId == accountId.Value,
                    cancellationToken);

            if (viewer is null)
            {
                throw new ValidationException(
                    "Complete your profile and enable discovery to view profiles.");
            }

            var interestIds = viewer.ProfileInterests
                .Select(selection => selection.InterestId)
                .ToList();

            string normalizedCareer = viewer.Career?.Trim().ToUpperInvariant() ?? "";

            var candidates = GetCandidateProfiles(accountId.Value);
            candidates = ApplyPreferenceFilters(candidates, viewer, today);

            var nearbyProfiles = ApplyDistanceFilter(candidates, viewer);

            return await nearbyProfiles
                .Select(candidate => new
                {
                    Candidate = candidate,
                    SharedInterestCount = candidate.Profile.ProfileInterests
                        .Count(selection => interestIds.Contains(selection.InterestId)),
                    CareerMatches = normalizedCareer != ""
                        && candidate.Profile.Career != null
                        && candidate.Profile.Career.Trim().ToUpper() == normalizedCareer
                })
                .OrderByDescending(result => result.SharedInterestCount)
                .ThenByDescending(result => result.CareerMatches)
                .ThenBy(result => result.Candidate.DistanceKm)
                .ThenBy(result => result.Candidate.Profile.AccountId)
                .Skip((int)offset)
                .Take(pageSize)
                .Select(result => new DiscoveryProfileResponse
                {
                    AccountId = result.Candidate.Profile.AccountId,
                    FirstName = result.Candidate.Profile.Account.FirstName,
                    Age = today.Year
                        - result.Candidate.Profile.Account.DateOfBirth.Year
                        - ((result.Candidate.Profile.Account.DateOfBirth.Month > today.Month
                            || (result.Candidate.Profile.Account.DateOfBirth.Month == today.Month
                                && result.Candidate.Profile.Account.DateOfBirth.Day > today.Day))
                            ? 1 : 0),
                    Gender = result.Candidate.Profile.Gender!.Value,
                    Bio = result.Candidate.Profile.Bio,
                    Career = result.Candidate.Profile.Career,
                    ApproximateDistanceKm = result.Candidate.DistanceKm < 5
                        ? 5
                        : (int)(Math.Ceiling(result.Candidate.DistanceKm / 5.0) * 5.0),
                    PrimaryPhotoId = result.Candidate.Profile.Photos
                        .Where(photo => photo.IsPrimary)
                        .Select(photo => photo.ProfilePhotoId)
                        .First(),
                    Interests = result.Candidate.Profile.ProfileInterests
                        .OrderBy(selection => selection.Interest.Name)
                        .ThenBy(selection => selection.InterestId)
                        .Select(selection => new InterestResponse
                        {
                            InterestId = selection.InterestId,
                            Name = selection.Interest.Name
                        })
                        .ToList(),
                    SharedInterestCount = result.SharedInterestCount
                })
                .ToListAsync(cancellationToken);
        }

        private IQueryable<Profile> GetCandidateProfiles(Guid accountId)
        {
            DateOnly today = DateOnly.FromDateTime(DateTime.UtcNow);

            return _context.Profiles
                .AsNoTracking()
                .Where(ProfileDiscoveryRules.IsEligible(today))
                .Where(profile => profile.AccountId != accountId)
                .Where(profile => !_context.AccountBlocks.Any(block =>
                    (block.BlockerAccountId == accountId
                        && block.BlockedAccountId == profile.AccountId)
                    || (block.BlockerAccountId == profile.AccountId
                        && block.BlockedAccountId == accountId)))
                .Where(profile => !_context.ProfileLikes.Any(like =>
                    like.FromAccountId == accountId
                    && like.ToAccountId == profile.AccountId))
                .Where(profile => !_context.Matches.Any(match =>
                    match.EndedAtUtc == null && ((match.Account1Id == accountId
                        && match.Account2Id == profile.AccountId)
                    || (match.Account2Id == accountId
                        && match.Account1Id == profile.AccountId))));
        }

        private static IQueryable<Profile> ApplyPreferenceFilters(
            IQueryable<Profile> candidates,
            Profile viewer,
            DateOnly today)
        {
            int minimumAge = viewer.PreferredMinAge!.Value;
            int maximumAge = Math.Min(viewer.PreferredMaxAge!.Value, 120);

            if (minimumAge > maximumAge)
            {
                return candidates.Where(profile => false);
            }

            DateOnly latestBirthDate = today.AddYears(-minimumAge);
            DateOnly earliestBirthDateExclusive = today.AddYears(-(maximumAge + 1));

            DateOnly viewerBirthDate = viewer.Account.DateOfBirth;
            int viewerAge = today.Year - viewerBirthDate.Year;

            if (today.Month < viewerBirthDate.Month
                || (today.Month == viewerBirthDate.Month
                    && today.Day < viewerBirthDate.Day))
            {
                viewerAge--;
            }

            Gender viewerGender = viewer.Gender!.Value;

            var preferredGenders = viewer.GenderPreferences
                .Select(preference => preference.Gender)
                .ToList();

            return candidates
                .Where(profile =>
                    profile.Account.DateOfBirth <= latestBirthDate
                    && profile.Account.DateOfBirth > earliestBirthDateExclusive)
                .Where(profile =>
                    profile.PreferredMinAge <= viewerAge
                    && profile.PreferredMaxAge >= viewerAge)
                .Where(profile =>
                    preferredGenders.Contains(profile.Gender!.Value))
                .Where(profile => profile.GenderPreferences.Any(preference =>
                    preference.Gender == viewerGender));
        }

        private sealed class DistanceCandidate
        {
            public Profile Profile { get; set; } = null!;

            public double DistanceKm { get; set; }
        }

        private static IQueryable<DistanceCandidate> ApplyDistanceFilter(
            IQueryable<Profile> candidates,
            Profile viewer)
        {
            var viewerLocation = viewer.Location
                ?? throw new InvalidOperationException(
                    "Viewer location is required for discovery.");

            if (viewerLocation.SRID != 4326)
            {
                throw new InvalidOperationException(
                    "Viewer location must use SRID 4326.");
            }

            double maximumDistance = viewer.MaxDistanceKm!.Value;

            return candidates
                .Where(profile =>
                    profile.Location != null
                    && profile.Location.SRID == 4326)
                .Select(profile => new DistanceCandidate
                {
                    Profile = profile,
                    DistanceKm = profile.Location!.Distance(viewerLocation) / 1000.0
                })
                .Where(candidate => candidate.DistanceKm <= maximumDistance);
        }
    }
}
