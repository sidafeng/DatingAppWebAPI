using DatingWebAPI.Data;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using System.Data;
using DatingWebAPI.Contracts;
using DatingWebAPI.Models;

namespace DatingWebAPI.Services
{
    public class LikeService
    {
        private readonly AccountContext _context;

        public LikeService(AccountContext context)
        {
            _context = context;
        }

        public async Task<LikeProfileResponse> LikeProfileAsync(
            string identityProviderUserId,
            Guid toAccountId,
            CancellationToken cancellationToken = default)
        {
            var strategy = _context.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                await using var transaction =
                    await _context.Database.BeginTransactionAsync(
                        IsolationLevel.Serializable,
                        cancellationToken);

                ProfileLike? addedLike = null;
                Match? addedMatch = null;
                var addedActivities = new List<ActivityEntry>();
                bool becameMatch = false;

                try
                {
                    Guid fromAccountId = await ValidateLikeAccountsAsync(
                        identityProviderUserId,
                        toAccountId,
                        cancellationToken);

                    bool isBlocked = await _context.AccountBlocks
                        .AnyAsync(
                            block =>
                                (block.BlockerAccountId == fromAccountId
                                    && block.BlockedAccountId == toAccountId)
                                || (block.BlockerAccountId == toAccountId
                                    && block.BlockedAccountId == fromAccountId),
                            cancellationToken);

                    if (isBlocked)
                    {
                        throw new ValidationException(
                            "This profile is unavailable.");
                    }

                    var pair = OrderAccountIds(fromAccountId, toAccountId);

                    var match = await _context.Matches
                        .AsNoTracking()
                        .SingleOrDefaultAsync(
                            match => match.Account1Id == pair.Account1Id
                                && match.Account2Id == pair.Account2Id,
                            cancellationToken);

                    bool alreadyLiked = await _context.ProfileLikes
                        .AnyAsync(
                            like => like.FromAccountId == fromAccountId
                                && like.ToAccountId == toAccountId,
                            cancellationToken);

                    if (!alreadyLiked)
                    {
                        addedLike = new ProfileLike
                        {
                            FromAccountId = fromAccountId,
                            ToAccountId = toAccountId
                        };

                        _context.ProfileLikes.Add(addedLike);
                        addedActivities.Add(new ActivityEntry { AccountId = fromAccountId, RelatedAccountId = toAccountId, Kind = ActivityKind.SentLike, SourceId = Guid.NewGuid(), OccurredAtUtc = addedLike.CreatedAtUtc });
                    }

                    bool likedBack = await _context.ProfileLikes
                        .AnyAsync(
                            like => like.FromAccountId == toAccountId
                                && like.ToAccountId == fromAccountId,
                            cancellationToken);

                    if (match is null && likedBack)
                    {
                        addedMatch = new Match
                        {
                            Account1Id = pair.Account1Id,
                            Account2Id = pair.Account2Id,
                            Account1HasSeen = fromAccountId == pair.Account1Id,
                            Account2HasSeen = fromAccountId == pair.Account2Id
                        };

                        _context.Matches.Add(addedMatch);
                        match = addedMatch;
                        becameMatch = true;
                    }

                    Guid activationId = Guid.NewGuid();
                    DateTimeOffset activationTime = DateTimeOffset.UtcNow;
                    if (match?.EndedAtUtc is not null && likedBack)
                    {
                        await _context.Matches
                            .Where(existing => existing.MatchId == match.MatchId)
                            .ExecuteUpdateAsync(
                                setters => setters.SetProperty(
                                    existing => existing.EndedAtUtc,
                                    (DateTimeOffset?)null)
                                    .SetProperty(existing => existing.NotificationId, activationId)
                                    .SetProperty(existing => existing.NotificationCreatedAtUtc, (DateTimeOffset?)activationTime)
                                    .SetProperty(existing => existing.Account1HasSeen, fromAccountId == pair.Account1Id)
                                    .SetProperty(existing => existing.Account2HasSeen, fromAccountId == pair.Account2Id),
                                cancellationToken);
                        match.EndedAtUtc = null;
                        match.NotificationId = activationId;
                        match.NotificationCreatedAtUtc = activationTime;
                        becameMatch = true;
                    }
                    if (becameMatch && match is not null)
                    {
                        DateTimeOffset time = match.NotificationCreatedAtUtc ?? match.CreatedAtUtc;
                        addedActivities.Add(new ActivityEntry { AccountId = pair.Account1Id, RelatedAccountId = pair.Account2Id, Kind = ActivityKind.Match, SourceId = match.NotificationId, MatchId = match.MatchId, OccurredAtUtc = time });
                        addedActivities.Add(new ActivityEntry { AccountId = pair.Account2Id, RelatedAccountId = pair.Account1Id, Kind = ActivityKind.Match, SourceId = match.NotificationId, MatchId = match.MatchId, OccurredAtUtc = time });
                    }
                    _context.ActivityEntries.AddRange(addedActivities);
                    await _context.SaveChangesAsync(cancellationToken);
                    await transaction.CommitAsync(cancellationToken);

                    return new LikeProfileResponse
                    {
                        LikedAccountId = toAccountId,
                        IsMatch = match is not null && match.EndedAtUtc is null,
                        MatchId = match?.EndedAtUtc is null ? match?.MatchId : null
                    };
                }
                catch
                {
                    foreach (var entry in addedActivities) _context.Entry(entry).State = EntityState.Detached;
                    if (addedLike is not null)
                    {
                        _context.Entry(addedLike).State = EntityState.Detached;
                    }

                    if (addedMatch is not null)
                    {
                        _context.Entry(addedMatch).State = EntityState.Detached;
                    }

                    throw;
                }
            });
        }

        public async Task<List<SentLikeResponse>> GetSentLikesAsync(string identityProviderUserId, int page = 1, CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(identityProviderUserId);
            const int pageSize = 20;
            long offset = ((long)page - 1) * pageSize;
            if (page < 1 || offset > int.MaxValue) throw new ValidationException("The requested page is invalid.");
            Guid? accountId = await _context.Accounts.Where(account => account.IdentityProviderUserId == identityProviderUserId)
                .Select(account => (Guid?)account.AccountId).SingleOrDefaultAsync(cancellationToken);
            if (accountId is null) throw new KeyNotFoundException("Your account was not found.");
            DateOnly today = DateOnly.FromDateTime(DateTime.UtcNow);
            var eligibleIds = _context.Profiles.Where(ProfileDiscoveryRules.IsEligible(today)).Select(profile => profile.AccountId);
            return await _context.ProfileLikes.AsNoTracking()
                .Where(like => like.FromAccountId == accountId.Value && eligibleIds.Contains(like.ToAccountId))
                .Where(like => !_context.ProfileLikes.Any(reverse => reverse.FromAccountId == like.ToAccountId && reverse.ToAccountId == accountId.Value))
                .Where(like => !_context.Matches.Any(match => match.EndedAtUtc == null
                    && ((match.Account1Id == accountId.Value && match.Account2Id == like.ToAccountId)
                        || (match.Account2Id == accountId.Value && match.Account1Id == like.ToAccountId))))
                .Where(like => !_context.AccountBlocks.Any(block =>
                    (block.BlockerAccountId == accountId.Value && block.BlockedAccountId == like.ToAccountId)
                    || (block.BlockerAccountId == like.ToAccountId && block.BlockedAccountId == accountId.Value)))
                .OrderByDescending(like => like.CreatedAtUtc).ThenBy(like => like.ToAccountId)
                .Skip((int)offset).Take(pageSize)
                .Select(like => new SentLikeResponse { AccountId = like.ToAccountId, FirstName = like.ToAccount.FirstName, LikedAtUtc = like.CreatedAtUtc })
                .ToListAsync(cancellationToken);
        }
        private static (Guid Account1Id, Guid Account2Id) OrderAccountIds(
            Guid firstAccountId,
            Guid secondAccountId)
        {
            return firstAccountId.CompareTo(secondAccountId) < 0
                ? (firstAccountId, secondAccountId)
                : (secondAccountId, firstAccountId);
        }

        private static void ValidateLikeRequest(
            Guid fromAccountId,
            Guid toAccountId)
        {
            if (fromAccountId == Guid.Empty || toAccountId == Guid.Empty)
            {
                throw new ValidationException(
                    "Both accounts must have valid IDs.");
            }

            if (fromAccountId == toAccountId)
            {
                throw new ValidationException(
                    "You cannot like your own profile.");
            }
        }

        private async Task<Guid> ValidateLikeAccountsAsync(
            string identityProviderUserId,
            Guid toAccountId,
            CancellationToken cancellationToken)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(identityProviderUserId);

            Guid? fromAccountId = await _context.Accounts
                .Where(account =>
                    account.IdentityProviderUserId == identityProviderUserId)
                .Select(account => (Guid?)account.AccountId)
                .SingleOrDefaultAsync(cancellationToken);

            if (fromAccountId is null)
            {
                throw new KeyNotFoundException(
                    "Create your account before liking a profile.");
            }

            ValidateLikeRequest(fromAccountId.Value, toAccountId);

            DateOnly today = DateOnly.FromDateTime(DateTime.UtcNow);

            var eligibleProfiles = _context.Profiles
                .Where(ProfileDiscoveryRules.IsEligible(today));

            bool senderIsEligible = await eligibleProfiles
                .AnyAsync(
                    profile => profile.AccountId == fromAccountId.Value,
                    cancellationToken);

            if (!senderIsEligible)
            {
                throw new ValidationException(
                    "Complete your profile and enable discovery before liking another profile.");
            }

            bool targetIsEligible = await eligibleProfiles
                .AnyAsync(
                    profile => profile.AccountId == toAccountId,
                    cancellationToken);

            if (!targetIsEligible)
            {
                throw new KeyNotFoundException(
                    "This profile is unavailable.");
            }

            return fromAccountId.Value;
        }
    }
}
