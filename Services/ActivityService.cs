using DatingWebAPI.Contracts;
using DatingWebAPI.Data;
using DatingWebAPI.Models;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
namespace DatingWebAPI.Services
{
    public class ActivityService
    {
        private readonly AccountContext _context;
        public ActivityService(AccountContext context) { _context = context; }
        public async Task<List<ActivityResponse>> GetAsync(string identity, int page, CancellationToken ct)
        {
            const int size = 20;
            long offset = ((long)page - 1) * size;
            if (page < 1 || offset > int.MaxValue) throw new ValidationException("The requested page is invalid.");
            Guid? ownerId = await _context.Accounts.Where(account => account.IdentityProviderUserId == identity).Select(account => (Guid?)account.AccountId).SingleOrDefaultAsync(ct);
            if (ownerId is null) throw new KeyNotFoundException("Your account was not found.");
            Guid owner = ownerId.Value;
            var eligible = _context.Profiles.Where(ProfileDiscoveryRules.IsEligible(DateOnly.FromDateTime(DateTime.UtcNow))).Select(profile => profile.AccountId);
            var batch = await _context.ActivityEntries.AsNoTracking().Where(entry => entry.AccountId == owner && !entry.RelatedAccount.IsAdmin)
                .Where(entry => !_context.AccountBlocks.Any(block => (block.BlockerAccountId == owner && block.BlockedAccountId == entry.RelatedAccountId) || (block.BlockerAccountId == entry.RelatedAccountId && block.BlockedAccountId == owner)))
                .OrderByDescending(entry => entry.OccurredAtUtc).ThenByDescending(entry => entry.ActivityEntryId)
                .Skip((int)offset).Take(size)
                .Select(entry => new
                {
                    entry.ActivityEntryId, entry.Kind, entry.SourceId, entry.RelatedAccountId, entry.OccurredAtUtc,
                    Name = entry.RelatedAccount.FirstName,
                    ActiveMatchId = _context.Matches.Where(match => match.EndedAtUtc == null && ((match.Account1Id == owner && match.Account2Id == entry.RelatedAccountId) || (match.Account2Id == owner && match.Account1Id == entry.RelatedAccountId))).Select(match => (Guid?)match.MatchId).FirstOrDefault(),
                    ConversationId = _context.Conversations.Where(conversation => (conversation.Account1Id == owner && conversation.Account2Id == entry.RelatedAccountId) || (conversation.Account2Id == owner && conversation.Account1Id == entry.RelatedAccountId)).Select(conversation => (Guid?)conversation.ConversationId).FirstOrDefault(),
                    Eligible = eligible.Contains(entry.RelatedAccountId)
                }).ToListAsync(ct);
            return batch.Select(entry => new ActivityResponse
            {
                ActivityId = entry.ActivityEntryId,
                Kind = entry.Kind.ToString(),
                RelatedAccountId = entry.RelatedAccountId,
                FirstName = entry.Kind == ActivityKind.SentLike && !entry.Eligible && !entry.ActiveMatchId.HasValue ? null : entry.Name,
                NotificationId = entry.Kind == ActivityKind.Match ? entry.SourceId : null,
                MatchId = entry.Kind == ActivityKind.Match ? entry.ActiveMatchId : null,
                ConversationId = entry.Kind == ActivityKind.SentLike ? null : entry.ConversationId,
                OccurredAtUtc = entry.OccurredAtUtc,
                CanViewProfile = entry.Eligible || entry.ActiveMatchId.HasValue,
                CanSendMessages = entry.ActiveMatchId.HasValue
            }).ToList();
        }
    }
}
