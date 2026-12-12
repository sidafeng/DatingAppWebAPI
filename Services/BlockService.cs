using DatingWebAPI.Data;
using DatingWebAPI.Contracts;
using System.ComponentModel.DataAnnotations;
using System.Data;
using DatingWebAPI.Models;
using Microsoft.EntityFrameworkCore;

namespace DatingWebAPI.Services
{
    public class BlockService
    {
        private readonly AccountContext _context;

        public BlockService(AccountContext context)
        {
            _context = context;
        }

        public async Task BlockAccountAsync(
            string identityProviderUserId,
            Guid blockedAccountId,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(identityProviderUserId);

            if (blockedAccountId == Guid.Empty)
            {
                throw new ValidationException("Select a valid account.");
            }

            var strategy = _context.Database.CreateExecutionStrategy();

            await strategy.ExecuteAsync(async () =>
            {
                await using var transaction =
                    await _context.Database.BeginTransactionAsync(
                        IsolationLevel.Serializable,
                        cancellationToken);

                AccountBlock? addedBlock = null;

                try
                {
                    Guid? blockerAccountId = await _context.Accounts
                        .Where(account =>
                            account.IdentityProviderUserId == identityProviderUserId)
                        .Select(account => (Guid?)account.AccountId)
                        .SingleOrDefaultAsync(cancellationToken);

                    if (blockerAccountId is null)
                    {
                        throw new KeyNotFoundException(
                            "Create your account before blocking another account.");
                    }

                    Guid blockerId = blockerAccountId.Value;

                    if (blockerId == blockedAccountId)
                    {
                        throw new ValidationException(
                            "You cannot block your own account.");
                    }

                    bool targetExists = await _context.Accounts
                        .AnyAsync(
                            account => account.AccountId == blockedAccountId,
                            cancellationToken);

                    if (!targetExists)
                    {
                        throw new KeyNotFoundException(
                            "The requested account was not found.");
                    }

                    bool alreadyBlocked = await _context.AccountBlocks
                        .AnyAsync(
                            block => block.BlockerAccountId == blockerId
                                && block.BlockedAccountId == blockedAccountId,
                            cancellationToken);

                    if (!alreadyBlocked)
                    {
                        addedBlock = new AccountBlock
                        {
                            BlockerAccountId = blockerId,
                            BlockedAccountId = blockedAccountId
                        };

                        _context.AccountBlocks.Add(addedBlock);
                    }

                    DateTimeOffset endedAtUtc = DateTimeOffset.UtcNow;

                    await _context.Matches
                        .Where(match =>
                            match.EndedAtUtc == null
                            && ((match.Account1Id == blockerId
                                    && match.Account2Id == blockedAccountId)
                                || (match.Account1Id == blockedAccountId
                                    && match.Account2Id == blockerId)))
                        .ExecuteUpdateAsync(
                            setters => setters.SetProperty(
                                match => match.EndedAtUtc,
                                (DateTimeOffset?)endedAtUtc),
                            cancellationToken);

                    await _context.ProfileLikes
                        .Where(like =>
                            (like.FromAccountId == blockerId
                                && like.ToAccountId == blockedAccountId)
                            || (like.FromAccountId == blockedAccountId
                                && like.ToAccountId == blockerId))
                        .ExecuteDeleteAsync(cancellationToken);

                    await _context.SaveChangesAsync(cancellationToken);
                    await transaction.CommitAsync(cancellationToken);
                }
                catch
                {
                    if (addedBlock is not null)
                    {
                        _context.Entry(addedBlock).State = EntityState.Detached;
                    }

                    throw;
                }
            });
        }

        public async Task UnblockAccountAsync(
            string identityProviderUserId,
            Guid blockedAccountId,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(identityProviderUserId);

            if (blockedAccountId == Guid.Empty)
            {
                throw new ValidationException("Select a valid account.");
            }

            Guid? blockerAccountId = await _context.Accounts
                .Where(account =>
                    account.IdentityProviderUserId == identityProviderUserId)
                .Select(account => (Guid?)account.AccountId)
                .SingleOrDefaultAsync(cancellationToken);

            if (blockerAccountId is null)
            {
                throw new KeyNotFoundException(
                    "Your account was not found.");
            }

            if (blockerAccountId.Value == blockedAccountId)
            {
                throw new ValidationException(
                    "You cannot unblock your own account.");
            }

            await _context.AccountBlocks
                .Where(block =>
                    block.BlockerAccountId == blockerAccountId.Value
                    && block.BlockedAccountId == blockedAccountId)
                .ExecuteDeleteAsync(cancellationToken);
        }

        public async Task<List<BlockedAccountResponse>> GetBlockedAccountsAsync(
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

            return await _context.AccountBlocks
                .AsNoTracking()
                .Where(block => block.BlockerAccountId == accountId.Value)
                .OrderByDescending(block => block.CreatedAtUtc)
                .ThenBy(block => block.BlockedAccountId)
                .Skip((int)offset)
                .Take(pageSize)
                .Select(block => new BlockedAccountResponse
                {
                    AccountId = block.BlockedAccountId,
                    FirstName = block.BlockedAccount.FirstName,
                    BlockedAtUtc = block.CreatedAtUtc
                })
                .ToListAsync(cancellationToken);
        }
    }
}
