using DatingWebAPI.Data;
using System.Data;
using DatingWebAPI.Contracts;
using DatingWebAPI.Models;
using System.ComponentModel.DataAnnotations;
using Microsoft.EntityFrameworkCore;

namespace DatingWebAPI.Services
{
    public class MessageService
    {
        private readonly AccountContext _context;

        public MessageService(AccountContext context)
        {
            _context = context;
        }

        public async Task<List<ConversationResponse>> GetConversationsAsync(
            string identityProviderUserId,
            CancellationToken cancellationToken = default)
        {
            Guid accountId = await GetAccountIdAsync(
                identityProviderUserId, cancellationToken);

            return await _context.Conversations
                .AsNoTracking()
                .Where(conversation =>
                    conversation.Account1Id == accountId
                    || conversation.Account2Id == accountId)
                .OrderByDescending(conversation =>
                    _context.Messages
                        .Where(message =>
                            message.ConversationId == conversation.ConversationId)
                        .Max(message => (DateTimeOffset?)message.SentAtUtc)
                    ?? conversation.CreatedAtUtc)
                .ThenBy(conversation => conversation.ConversationId)
                .Select(conversation => new ConversationResponse
                {
                    ConversationId = conversation.ConversationId,

                    OtherAccountId = conversation.Account1Id == accountId
                        ? conversation.Account2Id
                        : conversation.Account1Id,

                    OtherFirstName = conversation.Account1Id == accountId
                        ? conversation.Account2 == null
                            ? null
                            : conversation.Account2.FirstName
                        : conversation.Account1 == null
                            ? null
                            : conversation.Account1.FirstName,

                    CanSendMessages =
                        conversation.Account1Id != null
                        && conversation.Account2Id != null
                        && conversation.Match != null
                        && conversation.Match.EndedAtUtc == null
                        && ((conversation.Match.Account1Id == conversation.Account1Id
                                && conversation.Match.Account2Id == conversation.Account2Id)
                            || (conversation.Match.Account1Id == conversation.Account2Id
                                && conversation.Match.Account2Id == conversation.Account1Id))
                        && !_context.AccountBlocks.Any(block =>
                            (block.BlockerAccountId == conversation.Account1Id
                                && block.BlockedAccountId == conversation.Account2Id)
                            || (block.BlockerAccountId == conversation.Account2Id
                                && block.BlockedAccountId == conversation.Account1Id)),

                    UnreadCount = _context.Messages.Count(message =>
                        message.ConversationId == conversation.ConversationId
                        && message.SenderAccountId != accountId
                        && message.ReadAtUtc == null),

                    LastMessage = _context.Messages
                        .Where(message =>
                            message.ConversationId == conversation.ConversationId)
                        .OrderByDescending(message => message.SentAtUtc)
                        .ThenByDescending(message => message.MessageId)
                        .Select(message => new MessageResponse
                        {
                            MessageId = message.MessageId,
                            ConversationId = message.ConversationId,
                            SenderAccountId = message.SenderAccountId,
                            Content = message.Content,
                            SentAtUtc = message.SentAtUtc
                        })
                        .FirstOrDefault(),

                    CreatedAtUtc = conversation.CreatedAtUtc
                })
                .ToListAsync(cancellationToken);
        }

        public async Task<Guid> GetOrCreateConversationAsync(
            string identityProviderUserId,
            Guid matchId,
            CancellationToken cancellationToken = default)
        {
            Guid accountId = await GetAccountIdAsync(
                identityProviderUserId, cancellationToken);

            var strategy = _context.Database.CreateExecutionStrategy();

            return await strategy.ExecuteAsync(async () =>
            {
                await using var transaction =
                    await _context.Database.BeginTransactionAsync(
                        IsolationLevel.Serializable, cancellationToken);

                var match = await GetMyMatchAsync(
                    matchId, accountId, cancellationToken);

                Guid account1Id = match.Account1Id;
                Guid account2Id = match.Account2Id;

                if (account1Id.CompareTo(account2Id) > 0)
                {
                    (account1Id, account2Id) = (account2Id, account1Id);
                }

                Guid? existingId = await _context.Conversations
                    .Where(conversation =>
                        conversation.Account1Id == account1Id
                        && conversation.Account2Id == account2Id)
                    .Select(conversation => (Guid?)conversation.ConversationId)
                    .SingleOrDefaultAsync(cancellationToken);

                if (existingId.HasValue)
                {
                    await transaction.CommitAsync(cancellationToken);
                    return existingId.Value;
                }

                var conversation = new Conversation
                {
                    MatchId = match.MatchId,
                    Account1Id = account1Id,
                    Account2Id = account2Id
                };

                if (!await CanSendMessagesAsync(conversation, cancellationToken))
                {
                    throw new ValidationException(
                        "A conversation cannot be started for this match.");
                }

                try
                {
                    _context.Conversations.Add(conversation);
                    await _context.SaveChangesAsync(cancellationToken);
                    await transaction.CommitAsync(cancellationToken);

                    return conversation.ConversationId;
                }
                catch
                {
                    _context.Entry(conversation).State = EntityState.Detached;
                    throw;
                }
            });
        }

        public async Task<MessageResponse> SendMessageAsync(
            string identityProviderUserId,
            Guid conversationId,
            SendMessageRequest request,
            CancellationToken cancellationToken = default)
        {
            string content = ValidateMessageContent(request);

            Guid accountId = await GetAccountIdAsync(
                identityProviderUserId, cancellationToken);

            var message = new Message
            {
                ConversationId = conversationId,
                SenderAccountId = accountId,
                Content = content
            };

            var strategy = _context.Database.CreateExecutionStrategy();

            await strategy.ExecuteAsync(async () =>
            {
                await using var transaction =
                    await _context.Database.BeginTransactionAsync(
                        IsolationLevel.Serializable, cancellationToken);

                bool alreadySaved = await _context.Messages
                    .AnyAsync(existing => existing.MessageId == message.MessageId,
                        cancellationToken);

                if (!alreadySaved)
                {
                    var conversation = await GetMyConversationAsync(
                        conversationId, accountId, cancellationToken);

                    if (!await CanSendMessagesAsync(conversation, cancellationToken))
                    {
                        throw new ValidationException(
                            "You can no longer send messages in this conversation.");
                    }

                    var activity = new ActivityEntry
                    {
                        AccountId = (conversation.Account1Id == accountId ? conversation.Account2Id : conversation.Account1Id)!.Value,
                        RelatedAccountId = accountId, Kind = ActivityKind.Message, SourceId = message.MessageId,
                        ConversationId = conversationId, OccurredAtUtc = message.SentAtUtc
                    };
                    try
                    {
                        _context.Messages.Add(message);
                        _context.ActivityEntries.Add(activity);
                        await _context.SaveChangesAsync(cancellationToken);
                        await transaction.CommitAsync(cancellationToken);
                    }
                    catch
                    {
                        _context.Entry(message).State = EntityState.Detached;
                        _context.Entry(activity).State = EntityState.Detached;
                        throw;
                    }
                }
                else
                {
                    await transaction.CommitAsync(cancellationToken);
                }
            });

            return new MessageResponse
            {
                MessageId = message.MessageId,
                ConversationId = message.ConversationId,
                SenderAccountId = message.SenderAccountId,
                Content = message.Content,
                SentAtUtc = message.SentAtUtc
            };
        }

        public async Task<List<MessageResponse>> GetMessagesAsync(
            string identityProviderUserId,
            Guid conversationId,
            Guid? beforeMessageId = null,
            CancellationToken cancellationToken = default)
        {
            Guid accountId = await GetAccountIdAsync(
                identityProviderUserId, cancellationToken);

            await GetMyConversationAsync(
                conversationId, accountId, cancellationToken);

            var query = _context.Messages
                .AsNoTracking()
                .Where(message => message.ConversationId == conversationId);

            if (beforeMessageId.HasValue)
            {
                var bookmark = await query
                    .Where(message => message.MessageId == beforeMessageId.Value)
                    .Select(message => new
                    {
                        message.MessageId,
                        message.SentAtUtc
                    })
                    .SingleOrDefaultAsync(cancellationToken);

                if (bookmark is null)
                {
                    throw new ValidationException(
                        "The message bookmark was not found in this conversation.");
                }

                query = query.Where(message =>
                    message.SentAtUtc < bookmark.SentAtUtc
                    || (message.SentAtUtc == bookmark.SentAtUtc
                        && message.MessageId.CompareTo(bookmark.MessageId) < 0));
            }

            var messages = await query
                .OrderByDescending(message => message.SentAtUtc)
                .ThenByDescending(message => message.MessageId)
                .Take(50)
                .Select(message => new MessageResponse
                {
                    MessageId = message.MessageId,
                    ConversationId = message.ConversationId,
                    SenderAccountId = message.SenderAccountId,
                    Content = message.Content,
                    SentAtUtc = message.SentAtUtc
                })
                .ToListAsync(cancellationToken);

            messages.Reverse();

            return messages;
        }

        public async Task<int> GetUnreadCountAsync(
            string identityProviderUserId,
            CancellationToken cancellationToken = default)
        {
            Guid accountId = await GetAccountIdAsync(identityProviderUserId, cancellationToken);
            return await _context.Messages.CountAsync(message =>
                message.ReadAtUtc == null
                && message.SenderAccountId != accountId
                && (message.Conversation.Account1Id == accountId
                    || message.Conversation.Account2Id == accountId), cancellationToken);
        }

        public async Task MarkReadAsync(
            string identityProviderUserId,
            Guid conversationId,
            MarkConversationReadRequest request,
            CancellationToken cancellationToken = default)
        {
            Guid accountId = await GetAccountIdAsync(identityProviderUserId, cancellationToken);
            await GetMyConversationAsync(conversationId, accountId, cancellationToken);
            Validator.ValidateObject(request, new ValidationContext(request), validateAllProperties: true);
            var messageIds = request.MessageIds.Distinct().ToList();
            int found = await _context.Messages.CountAsync(message =>
                message.ConversationId == conversationId && messageIds.Contains(message.MessageId), cancellationToken);
            if (found != messageIds.Count)
                throw new ValidationException("Some messages were not found in this conversation.");

            // A delayed send can have an older timestamp: acknowledge only fetched IDs.
            await _context.Messages
                .Where(message => message.ConversationId == conversationId
                    && (message.Conversation.Account1Id == accountId
                        || message.Conversation.Account2Id == accountId)
                    && message.SenderAccountId != accountId
                    && message.ReadAtUtc == null
                    && messageIds.Contains(message.MessageId))
                .ExecuteUpdateAsync(setters => setters.SetProperty(
                    message => message.ReadAtUtc, (DateTimeOffset?)DateTimeOffset.UtcNow), cancellationToken);
        }

        private static string ValidateMessageContent(SendMessageRequest request)
        {
            ArgumentNullException.ThrowIfNull(request);

            Validator.ValidateObject(
                request,
                new ValidationContext(request),
                validateAllProperties: true);

            if (request.Content.Length == 0)
            {
                throw new ValidationException("Enter a message.");
            }

            return request.Content;
        }

        private async Task<bool> CanSendMessagesAsync(
            Conversation conversation,
            CancellationToken cancellationToken)
        {
            if (conversation.MatchId is null
                || conversation.Account1Id is null
                || conversation.Account2Id is null)
            {
                return false;
            }

            Guid account1Id = conversation.Account1Id.Value;
            Guid account2Id = conversation.Account2Id.Value;

            return await _context.Matches.AnyAsync(
                match =>
                    match.MatchId == conversation.MatchId.Value
                    && match.EndedAtUtc == null
                    && ((match.Account1Id == account1Id
                            && match.Account2Id == account2Id)
                        || (match.Account1Id == account2Id
                            && match.Account2Id == account1Id))
                    && !_context.AccountBlocks.Any(block =>
                        (block.BlockerAccountId == account1Id
                            && block.BlockedAccountId == account2Id)
                        || (block.BlockerAccountId == account2Id
                            && block.BlockedAccountId == account1Id)),
                cancellationToken);
        }

        private async Task<Guid> GetAccountIdAsync(
            string identityProviderUserId,
            CancellationToken cancellationToken)
        {
            ArgumentException.ThrowIfNullOrWhiteSpace(identityProviderUserId);

            Guid? accountId = await _context.Accounts
                .Where(account =>
                    account.IdentityProviderUserId == identityProviderUserId)
                .Select(account => (Guid?)account.AccountId)
                .SingleOrDefaultAsync(cancellationToken);

            if (accountId is null)
            {
                throw new KeyNotFoundException("Your account was not found.");
            }

            return accountId.Value;
        }

        private async Task<Match> GetMyMatchAsync(
            Guid matchId,
            Guid accountId,
            CancellationToken cancellationToken)
        {
            if (matchId == Guid.Empty)
            {
                throw new ValidationException("Select a valid match.");
            }

            var match = await _context.Matches
                .AsNoTracking()
                .Where(match =>
                    match.MatchId == matchId
                    && (match.Account1Id == accountId
                        || match.Account2Id == accountId))
                .SingleOrDefaultAsync(cancellationToken);

            if (match is null)
            {
                throw new KeyNotFoundException("The match was not found.");
            }

            return match;
        }

        private async Task<Conversation> GetMyConversationAsync(
            Guid conversationId,
            Guid accountId,
            CancellationToken cancellationToken)
        {
            if (conversationId == Guid.Empty)
            {
                throw new ValidationException("Select a valid conversation.");
            }

            var conversation = await _context.Conversations
                .AsNoTracking()
                .Where(conversation =>
                    conversation.ConversationId == conversationId
                    && (conversation.Account1Id == accountId
                        || conversation.Account2Id == accountId))
                .SingleOrDefaultAsync(cancellationToken);

            if (conversation is null)
            {
                throw new KeyNotFoundException("The conversation was not found.");
            }

            return conversation;
        }
    }
}
