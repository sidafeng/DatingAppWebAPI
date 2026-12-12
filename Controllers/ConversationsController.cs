using DatingWebAPI.Services;
using DatingWebAPI.Contracts;
using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace DatingWebAPI.Controllers
{
    [Authorize]
    [ApiController]
    [Route("api/conversations")]
    public class ConversationsController : ControllerBase
    {
        private readonly MessageService _messageService;

        public ConversationsController(MessageService messageService)
        {
            _messageService = messageService;
        }

        [HttpGet("unread-count")]
        public async Task<ActionResult> GetUnreadCount(CancellationToken cancellationToken)
        {
            string? identity = User.FindFirst("oid")?.Value;
            if (string.IsNullOrWhiteSpace(identity)) return Forbid();
            try
            {
                return Ok(new { UnreadCount = await _messageService.GetUnreadCountAsync(identity, cancellationToken) });
            }
            catch (KeyNotFoundException exception)
            {
                return Problem(statusCode: 404, title: "Account not found.", detail: exception.Message);
            }
        }

        [HttpPut("{conversationId:guid}/read")]
        public async Task<IActionResult> MarkRead(Guid conversationId,
            [FromBody] MarkConversationReadRequest request, CancellationToken cancellationToken)
        {
            string? identity = User.FindFirst("oid")?.Value;
            if (string.IsNullOrWhiteSpace(identity)) return Forbid();
            try
            {
                await _messageService.MarkReadAsync(identity, conversationId, request, cancellationToken);
                return NoContent();
            }
            catch (ValidationException exception)
            {
                return Problem(statusCode: 400, title: "Invalid read request.", detail: exception.Message);
            }
            catch (KeyNotFoundException exception)
            {
                return Problem(statusCode: 404, title: "Conversation not found.", detail: exception.Message);
            }
        }

        [HttpGet("{conversationId:guid}/messages")]
        public async Task<ActionResult<List<MessageResponse>>> GetMessages(
            Guid conversationId,
            [FromQuery] Guid? beforeMessageId,
            CancellationToken cancellationToken)
        {
            string? identityProviderUserId = User.FindFirst("oid")?.Value;

            if (string.IsNullOrWhiteSpace(identityProviderUserId))
            {
                return Forbid();
            }

            try
            {
                var messages = await _messageService.GetMessagesAsync(
                    identityProviderUserId,
                    conversationId,
                    beforeMessageId,
                    cancellationToken);

                return Ok(messages);
            }
            catch (ValidationException exception)
            {
                return Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Invalid message history request.",
                    detail: exception.Message);
            }
            catch (KeyNotFoundException exception)
            {
                return Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Conversation not found.",
                    detail: exception.Message);
            }
        }

        [HttpPost("{conversationId:guid}/messages")]
        public async Task<ActionResult<MessageResponse>> SendMessage(
            Guid conversationId,
            [FromBody] SendMessageRequest request,
            CancellationToken cancellationToken)
        {
            string? identityProviderUserId = User.FindFirst("oid")?.Value;

            if (string.IsNullOrWhiteSpace(identityProviderUserId))
            {
                return Forbid();
            }

            try
            {
                var message = await _messageService.SendMessageAsync(
                    identityProviderUserId,
                    conversationId,
                    request,
                    cancellationToken);

                return StatusCode(StatusCodes.Status201Created, message);
            }
            catch (ValidationException exception)
            {
                return Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Message could not be sent.",
                    detail: exception.Message);
            }
            catch (KeyNotFoundException exception)
            {
                return Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Conversation not found.",
                    detail: exception.Message);
            }
        }

        [HttpPut("for-match/{matchId:guid}")]
        public async Task<ActionResult> OpenConversation(
            Guid matchId,
            CancellationToken cancellationToken)
        {
            string? identityProviderUserId = User.FindFirst("oid")?.Value;

            if (string.IsNullOrWhiteSpace(identityProviderUserId))
            {
                return Forbid();
            }

            try
            {
                Guid conversationId =
                    await _messageService.GetOrCreateConversationAsync(
                        identityProviderUserId,
                        matchId,
                        cancellationToken);

                return Ok(new { ConversationId = conversationId });
            }
            catch (ValidationException exception)
            {
                return Problem(
                    statusCode: StatusCodes.Status400BadRequest,
                    title: "Conversation could not be opened.",
                    detail: exception.Message);
            }
            catch (KeyNotFoundException exception)
            {
                return Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Match not found.",
                    detail: exception.Message);
            }
        }

        [HttpGet]
        public async Task<ActionResult<List<ConversationResponse>>> GetConversations(
            CancellationToken cancellationToken)
        {
            string? identityProviderUserId = User.FindFirst("oid")?.Value;

            if (string.IsNullOrWhiteSpace(identityProviderUserId))
            {
                return Forbid();
            }

            try
            {
                var conversations = await _messageService.GetConversationsAsync(
                    identityProviderUserId,
                    cancellationToken);

                return Ok(conversations);
            }
            catch (KeyNotFoundException exception)
            {
                return Problem(
                    statusCode: StatusCodes.Status404NotFound,
                    title: "Account not found.",
                    detail: exception.Message);
            }
        }
    }
}
