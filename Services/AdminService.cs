using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Linq.Expressions;
using DatingWebAPI.Contracts;
using DatingWebAPI.Data;
using DatingWebAPI.Models;
using DatingWebAPI.Security;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace DatingWebAPI.Services
{
    public class AdminService
    {
        private readonly AccountContext _context;
        private readonly AccountService _accounts;
        private readonly ProfileService _profiles;
        private readonly IPasswordHasher<Account> _hasher;
        public AdminService(AccountContext context, AccountService accounts, ProfileService profiles, IPasswordHasher<Account> hasher)
        {
            _context = context; _accounts = accounts; _profiles = profiles; _hasher = hasher;
        }
        private async Task EnsureAdminAsync(string identity, CancellationToken ct)
        {
            if (identity != AdminIdentity.ProviderId || !await _context.Accounts.AnyAsync(a => a.AccountId == AdminIdentity.AccountId && a.IdentityProviderUserId == identity && a.IsAdmin, ct))
                throw new UnauthorizedAccessException("Administrator access is required.");
        }
        private static readonly Expression<Func<Account, AdminAccountResponse>> AccountProjection = account => new AdminAccountResponse
        {
            AccountId = account.AccountId, FirstName = account.FirstName, LastName = account.LastName,
            MiddleInitial = account.MiddleInitial, Email = account.Email, PhoneNumber = account.PhoneNumber,
            DateOfBirth = account.DateOfBirth, CreatedAtUtc = account.CreatedAtUtc, IsAdmin = account.IsAdmin
        };
        public async Task<AdminAccountListResponse> GetAccountsAsync(string identity, string? search, int page, int pageSize, CancellationToken ct)
        {
            await EnsureAdminAsync(identity, ct);
            if (pageSize is not (10 or 50 or 100)) throw new ValidationException("Select 10, 50, or 100 accounts per page.");
            if (page < 1 || (long)(page - 1) * pageSize > int.MaxValue) throw new ValidationException("Select a valid page.");
            string term = search?.Trim() ?? string.Empty;
            if (term.Length > 200) throw new ValidationException("Search must be 200 characters or fewer.");
            var query = _context.Accounts.AsNoTracking();
            if (term.Length > 0) query = query.Where(a => a.FirstName.Contains(term) || a.LastName.Contains(term) || a.Email.Contains(term));
            int total = await query.CountAsync(ct);
            var items = await query.OrderByDescending(a => a.IsAdmin).ThenBy(a => a.FirstName).ThenBy(a => a.AccountId)
                .Skip((page - 1) * pageSize).Take(pageSize).Select(AccountProjection).ToListAsync(ct);
            return new AdminAccountListResponse { Page = page, PageSize = pageSize, TotalCount = total, Items = items };
        }
        public async Task<AdminAccountResponse> GetAccountAsync(string identity, Guid accountId, CancellationToken ct)
        {
            await EnsureAdminAsync(identity, ct);
            var result = await _context.Accounts.AsNoTracking().Where(a => a.AccountId == accountId).Select(AccountProjection).SingleOrDefaultAsync(ct)
                ?? throw new KeyNotFoundException("The account was not found.");
            string targetIdentity = await _context.Accounts.Where(a => a.AccountId == accountId).Select(a => a.IdentityProviderUserId).SingleAsync(ct);
            result.Profile = await _profiles.GetMyProfileAsync(targetIdentity, ct);
            return result;
        }
        private async Task<Account> GetTargetAsync(Guid id, CancellationToken ct) => await _context.Accounts.SingleOrDefaultAsync(a => a.AccountId == id, ct)
            ?? throw new KeyNotFoundException("The account was not found.");
        private static void RequireRegularAccount(Account target)
        {
            if (target.IsAdmin || target.AccountId == AdminIdentity.AccountId)
                throw new ValidationException("This action cannot be applied to the predefined administrator.");
        }
        private async Task WriteAsync(string identity, Guid targetId, string actionName, Func<Task> action, CancellationToken ct)
        {
            Guid operationId = Guid.NewGuid();
            await _context.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();
                await using var transaction = await _context.Database.BeginTransactionAsync(IsolationLevel.Serializable, ct);
                await EnsureAdminAsync(identity, ct);
                if (await _context.AdminAuditLogs.AnyAsync(log => log.AdminAuditLogId == operationId, ct))
                { await transaction.CommitAsync(ct); return; }
                await action();
                _context.AdminAuditLogs.Add(new AdminAuditLog { AdminAuditLogId = operationId, ActorAccountId = AdminIdentity.AccountId, TargetAccountId = targetId, Action = actionName });
                await _context.SaveChangesAsync(ct);
                await transaction.CommitAsync(ct);
            });
        }
        public async Task<AdminAccountResponse> UpdateAccountAsync(string identity, Guid id, AdminUpdateAccountRequest request, CancellationToken ct)
        {
            await EnsureAdminAsync(identity, ct);
            ArgumentNullException.ThrowIfNull(request);
            Validator.ValidateObject(request, new ValidationContext(request), true);
            AccountRules.ValidateDateOfBirth(request.DateOfBirth!.Value);
            await WriteAsync(identity, id, "AccountUpdated", async () =>
            {
                var target = await GetTargetAsync(id, ct);
                string email = request.Email.Trim();
                string normalized = email.ToUpperInvariant();
                if (await _context.Accounts.AnyAsync(a => a.AccountId != id && a.NormalizedEmail == normalized, ct))
                    throw new ValidationException("An account with this email already exists.");
                if (target.NormalizedEmail != normalized) target.TokenVersion++;
                target.FirstName = request.FirstName.Trim(); target.LastName = request.LastName.Trim();
                target.MiddleInitial = string.IsNullOrWhiteSpace(request.MiddleInitial) ? null : request.MiddleInitial.Trim();
                target.Email = email; target.NormalizedEmail = normalized;
                target.PhoneNumber = string.IsNullOrWhiteSpace(request.PhoneNumber) ? null : request.PhoneNumber.Trim();
                target.DateOfBirth = request.DateOfBirth.Value;
            }, ct);
            return await GetAccountAsync(identity, id, ct);
        }
        public async Task<MyProfileResponse> UpdateProfileAsync(string identity, Guid id, UpdateProfileRequest request, CancellationToken ct)
        {
            string? targetIdentity = null;
            await WriteAsync(identity, id, "ProfileUpdated", async () =>
            {
                var target = await GetTargetAsync(id, ct); RequireRegularAccount(target);
                targetIdentity = target.IdentityProviderUserId;
                if (await _profiles.UpdateMyProfileAsync(targetIdentity, request, ct) is null) throw new KeyNotFoundException("The account was not found.");
            }, ct);
            targetIdentity ??= await _context.Accounts.Where(a => a.AccountId == id).Select(a => a.IdentityProviderUserId).SingleAsync(ct);
            return await _profiles.GetMyProfileAsync(targetIdentity, ct) ?? throw new KeyNotFoundException("The profile was not found.");
        }
        public async Task ResetPasswordAsync(string identity, Guid id, AdminResetPasswordRequest request, CancellationToken ct)
        {
            await EnsureAdminAsync(identity, ct);
            ArgumentNullException.ThrowIfNull(request);
            Validator.ValidateObject(request, new ValidationContext(request), true);
            await WriteAsync(identity, id, "PasswordReset", async () =>
            {
                var target = await GetTargetAsync(id, ct); RequireRegularAccount(target);
                target.PasswordHash = _hasher.HashPassword(target, request.NewPassword);
                target.TokenVersion++;
            }, ct);
        }
        public Task DeleteAccountAsync(string identity, Guid id, CancellationToken ct) => WriteAsync(identity, id, "AccountDeleted", async () =>
        {
            var target = await GetTargetAsync(id, ct); RequireRegularAccount(target);
            await _accounts.DeleteAccountDataAsync(id, ct);
        }, ct);
        public async Task<List<AdminAuditResponse>> GetAuditAsync(string identity, CancellationToken ct)
        {
            await EnsureAdminAsync(identity, ct);
            return await _context.AdminAuditLogs.AsNoTracking().OrderByDescending(log => log.CreatedAtUtc).ThenByDescending(log => log.AdminAuditLogId).Take(100)
                .Select(log => new AdminAuditResponse { ActorAccountId = log.ActorAccountId, TargetAccountId = log.TargetAccountId, Action = log.Action, CreatedAtUtc = log.CreatedAtUtc }).ToListAsync(ct);
        }
    }
}