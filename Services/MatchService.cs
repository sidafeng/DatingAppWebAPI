using System.ComponentModel.DataAnnotations;
using System.Data;
using DatingWebAPI.Contracts;
using DatingWebAPI.Data;
using Microsoft.EntityFrameworkCore;

namespace DatingWebAPI.Services
{
    public class MatchService
    {
        private readonly AccountContext _context;

        public MatchService(AccountContext context)
        {
            _context = context;
        }

        public async Task<List<MatchResponse>> GetMyMatchesAsync(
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

            Guid currentAccountId = accountId.Value;

            return await VisibleMatches(currentAccountId)
                .AsNoTracking()
                .OrderByDescending(match => match.CreatedAtUtc)
                .ThenBy(match => match.MatchId)
                .Skip((int)offset)
                .Take(pageSize)
                .Select(match => new MatchResponse
                {
                    MatchId = match.MatchId,
                    NotificationId = match.NotificationId,
                    IsNew = match.Account1Id == currentAccountId ? !match.Account1HasSeen : !match.Account2HasSeen,
                    OtherAccountId = match.Account1Id == currentAccountId
                        ? match.Account2Id
                        : match.Account1Id,
                    FirstName = match.Account1Id == currentAccountId
                        ? match.Account2.FirstName
                        : match.Account1.FirstName,
                    MatchedAtUtc = match.CreatedAtUtc
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<MatchNotificationResponse> GetNotificationsAsync(string identityProviderUserId, CancellationToken cancellationToken = default)
        {
            Guid accountId = await GetAccountIdAsync(identityProviderUserId, cancellationToken);
            var unseen = VisibleMatches(accountId).Where(match =>
                match.Account1Id == accountId ? !match.Account1HasSeen : !match.Account2HasSeen);
            int count = await unseen.CountAsync(cancellationToken);
            var latest = await unseen.OrderByDescending(match => match.NotificationCreatedAtUtc ?? match.CreatedAtUtc).ThenBy(match => match.MatchId)
                .Select(match => new
                {
                    match.NotificationId,
                    FirstName = match.Account1Id == accountId ? match.Account2.FirstName : match.Account1.FirstName
                }).FirstOrDefaultAsync(cancellationToken);
            return new MatchNotificationResponse { UnreadCount = count, LatestNotificationId = latest?.NotificationId, LatestFirstName = latest?.FirstName };
        }

        public async Task MarkSeenAsync(string identityProviderUserId, SeenMatchesRequest request, CancellationToken cancellationToken = default)
        {
            Validator.ValidateObject(request, new ValidationContext(request), validateAllProperties: true);
            if (request.Matches.Any(match => match is null)) throw new ValidationException("Select valid matches.");
            Guid accountId = await GetAccountIdAsync(identityProviderUserId, cancellationToken);
            foreach (var seen in request.Matches.DistinctBy(match => (match.MatchId, match.NotificationId)))
            {
                var query = VisibleMatches(accountId).Where(match => match.MatchId == seen.MatchId && match.NotificationId == seen.NotificationId);
                await query.Where(match => match.Account1Id == accountId && !match.Account1HasSeen)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(match => match.Account1HasSeen, true), cancellationToken);
                await query.Where(match => match.Account2Id == accountId && !match.Account2HasSeen)
                    .ExecuteUpdateAsync(setters => setters.SetProperty(match => match.Account2HasSeen, true), cancellationToken);
            }
        }

        private IQueryable<DatingWebAPI.Models.Match> VisibleMatches(Guid accountId) => _context.Matches.Where(match =>
            match.EndedAtUtc == null && (match.Account1Id == accountId || match.Account2Id == accountId)
            && !_context.AccountBlocks.Any(block =>
                (block.BlockerAccountId == match.Account1Id && block.BlockedAccountId == match.Account2Id)
                || (block.BlockerAccountId == match.Account2Id && block.BlockedAccountId == match.Account1Id)));

        private async Task<Guid> GetAccountIdAsync(string identityProviderUserId, CancellationToken cancellationToken)
        {
            Guid? id = await _context.Accounts.Where(account => account.IdentityProviderUserId == identityProviderUserId)
                .Select(account => (Guid?)account.AccountId).SingleOrDefaultAsync(cancellationToken);
            return id ?? throw new KeyNotFoundException("Your account was not found.");
        }

        public async Task UnmatchAsync(
            string identityProviderUserId,
            Guid matchId,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(identityProviderUserId);

            if (matchId == Guid.Empty)
            {
                throw new ValidationException("Select a valid match.");
            }

            var strategy = _context.Database.CreateExecutionStrategy();

            await strategy.ExecuteAsync(async () =>
            {
                await using var transaction =
                    await _context.Database.BeginTransactionAsync(
                        IsolationLevel.Serializable,
                        cancellationToken);

                Guid? accountId = await _context.Accounts
                    .Where(account =>
                        account.IdentityProviderUserId == identityProviderUserId)
                    .Select(account => (Guid?)account.AccountId)
                    .SingleOrDefaultAsync(cancellationToken);

                if (accountId is null)
                {
                    throw new KeyNotFoundException("Your account was not found.");
                }

                var match = await _context.Matches
                    .AsNoTracking()
                    .Where(match =>
                        match.MatchId == matchId
                        && (match.Account1Id == accountId.Value
                            || match.Account2Id == accountId.Value))
                    .Select(match => new
                    {
                        match.Account1Id,
                        match.Account2Id
                    })
                    .SingleOrDefaultAsync(cancellationToken);

                if (match is null)
                {
                    throw new KeyNotFoundException("The match was not found.");
                }

                DateTimeOffset endedAtUtc = DateTimeOffset.UtcNow;

                await _context.Matches
                    .Where(match =>
                        match.MatchId == matchId
                        && match.EndedAtUtc == null)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(
                            match => match.EndedAtUtc,
                            (DateTimeOffset?)endedAtUtc),
                        cancellationToken);

                await _context.ProfileLikes
                    .Where(like =>
                        (like.FromAccountId == match.Account1Id
                            && like.ToAccountId == match.Account2Id)
                        || (like.FromAccountId == match.Account2Id
                            && like.ToAccountId == match.Account1Id))
                    .ExecuteDeleteAsync(cancellationToken);

                await transaction.CommitAsync(cancellationToken);
            });
        }
    }
}
