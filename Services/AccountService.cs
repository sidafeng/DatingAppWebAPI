using DatingWebAPI.Data;
using DatingWebAPI.Security;
using Microsoft.AspNetCore.Identity;
using System.Data;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;
using DatingWebAPI.Contracts;
using DatingWebAPI.Models;
using DatingWebAPI.Exceptions;

namespace DatingWebAPI.Services
{
    public class AccountService
    {

        private readonly AccountContext _context;
        private readonly IPasswordHasher<Account> _passwordHasher;

        public AccountService(
            AccountContext context,
            IPasswordHasher<Account> passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        public async Task<Guid> CreateAccountAsync(
            CreateAccountRequest request,
            CancellationToken cancellationToken = default)
        {
            Validator.ValidateObject(request, new ValidationContext(request), validateAllProperties: true);

            DateOnly dateOfBirth = request.DateOfBirth!.Value;
            AccountRules.ValidateDateOfBirth(dateOfBirth);

            string email = request.Email.Trim();
            string normalizedEmail = email.ToUpperInvariant();

            bool emailExists = await _context.Accounts.AnyAsync(account => account.NormalizedEmail == normalizedEmail, cancellationToken);

            if (emailExists)
            {
                throw new DuplicateEmailException();
            }

            var account = new Account
            {
                IdentityProviderUserId = $"local-{Guid.NewGuid():N}",
                FirstName = request.FirstName.Trim(),
                LastName = request.LastName.Trim(),
                MiddleInitial = string.IsNullOrWhiteSpace(request.MiddleInitial) ? null : request.MiddleInitial.Trim(),
                Email = email,
                NormalizedEmail = normalizedEmail,
                PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim(),
                DateOfBirth = dateOfBirth


            };

            account.PasswordHash =
                _passwordHasher.HashPassword(account, request.Password);

            _context.Accounts.Add(account);
            await _context.SaveChangesAsync(cancellationToken);
            return account.AccountId;
        }



        public async Task<Account?> VerifyLoginAsync(
            LoginRequest request,
            CancellationToken cancellationToken = default)
        {
            ArgumentNullException.ThrowIfNull(request);

            Validator.ValidateObject(
                request,
                new ValidationContext(request),
                validateAllProperties: true);

            string normalizedEmail = request.Email.Trim().ToUpperInvariant();

            var account = await _context.Accounts
                .SingleOrDefaultAsync(
                    account => account.NormalizedEmail == normalizedEmail,
                    cancellationToken);

            if (account?.PasswordHash is null)
            {
                return null;
            }

            var result = _passwordHasher.VerifyHashedPassword(
                account, account.PasswordHash, request.Password);

            if (result == PasswordVerificationResult.Failed)
            {
                return null;
            }

            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                account.PasswordHash =
                    _passwordHasher.HashPassword(account, request.Password);

                await _context.SaveChangesAsync(cancellationToken);
            }

            return account;
        }

        public async Task DeleteMyAccountAsync(
            string identityProviderUserId,
            CancellationToken cancellationToken = default)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(identityProviderUserId);

            var strategy = _context.Database.CreateExecutionStrategy();

            await strategy.ExecuteAsync(async () =>
            {
                await using var transaction =
                    await _context.Database.BeginTransactionAsync(
                        IsolationLevel.Serializable, cancellationToken);

                Guid? accountId = await _context.Accounts
                    .Where(account =>
                        account.IdentityProviderUserId == identityProviderUserId)
                    .Select(account => (Guid?)account.AccountId)
                    .SingleOrDefaultAsync(cancellationToken);

                if (accountId is null)
                {
                    await transaction.CommitAsync(cancellationToken);
                    return;
                }

                Guid deletedAccountId = accountId.Value;

                if (await _context.Accounts.AnyAsync(account => account.AccountId == deletedAccountId && (account.IsAdmin || account.AccountId == AdminIdentity.AccountId), cancellationToken))
                    throw new ValidationException("The predefined administrator cannot be deleted.");
                await DeleteAccountDataAsync(deletedAccountId, cancellationToken);
                await transaction.CommitAsync(cancellationToken);
            });
        }
        internal async Task DeleteAccountDataAsync(Guid deletedAccountId, CancellationToken cancellationToken)
        {
                await _context.ActivityEntries.Where(entry => entry.AccountId == deletedAccountId || entry.RelatedAccountId == deletedAccountId).ExecuteDeleteAsync(cancellationToken);
                await _context.Messages
                    .Where(message => message.SenderAccountId == deletedAccountId)
                    .ExecuteDeleteAsync(cancellationToken);

                await _context.Conversations
                    .Where(conversation =>
                        conversation.Account1Id == deletedAccountId
                        || conversation.Account2Id == deletedAccountId
                        || _context.Matches.Any(match =>
                            match.MatchId == conversation.MatchId
                            && (match.Account1Id == deletedAccountId
                                || match.Account2Id == deletedAccountId)))
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(
                            conversation => conversation.MatchId, (Guid?)null),
                        cancellationToken);

                await _context.Conversations
                    .Where(conversation =>
                        conversation.Account1Id == deletedAccountId)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(
                            conversation => conversation.Account1Id, (Guid?)null),
                        cancellationToken);

                await _context.Conversations
                    .Where(conversation =>
                        conversation.Account2Id == deletedAccountId)
                    .ExecuteUpdateAsync(
                        setters => setters.SetProperty(
                            conversation => conversation.Account2Id, (Guid?)null),
                        cancellationToken);

                await _context.ProfileLikes
                    .Where(like =>
                        like.FromAccountId == deletedAccountId
                        || like.ToAccountId == deletedAccountId)
                    .ExecuteDeleteAsync(cancellationToken);

                await _context.AccountBlocks
                    .Where(block =>
                        block.BlockerAccountId == deletedAccountId
                        || block.BlockedAccountId == deletedAccountId)
                    .ExecuteDeleteAsync(cancellationToken);

                await _context.Matches
                    .Where(match =>
                        match.Account1Id == deletedAccountId
                        || match.Account2Id == deletedAccountId)
                    .ExecuteDeleteAsync(cancellationToken);

                await _context.Accounts
                    .Where(account => account.AccountId == deletedAccountId)
                    .ExecuteDeleteAsync(cancellationToken);


        }
    }
}
