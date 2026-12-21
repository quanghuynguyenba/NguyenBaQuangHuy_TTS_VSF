using System.Diagnostics;
using Conversations.Application.UseCases;
using Conversations.Domain;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Logging;
using Users.Contracts;

namespace Conversations.Api;

public static partial class ConversationsEndpoints
{
    public static IEndpointRouteBuilder MapConversationsEndpoints(this IEndpointRouteBuilder app)
    {
        var group = app.MapGroup("/api/conversations").WithTags("Conversations");

        group.MapPost("/", CreateConversationAsync);
        group.MapGet("/{id:guid}", GetConversationAsync);
        group.MapPost("/{id:guid}/messages/stream", StreamMessageAsync);

        return app;
    }

    private static async Task<IResult> CreateConversationAsync(
        CreateConversationHandler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(ct);
        if (result.IsFailure)
        {
            return ToProblemResult(result.Error);
        }

        var c = result.Value;
        return Results.Created(
            $"/api/conversations/{c.Id}",
            new CreateConversationResponse(c.Id, c.Title, c.CreatedAt));
    }

    private static async Task<IResult> GetConversationAsync(
        Guid id,
        GetConversationHandler handler,
        CancellationToken ct)
    {
        var result = await handler.HandleAsync(id, ct);
        if (result.IsFailure)
        {
            return ToProblemResult(result.Error);
        }

        var c = result.Value;
        var messages = c.Messages
            .OrderBy(m => m.SequenceNumber)
            .Select(m => new MessageItemResponse(
                m.Id,
                m.Role == MessageRole.Assistant ? "assistant" : "user",
                m.Content,
                m.SequenceNumber,
                m.CreatedAt))
            .ToArray();

        return Results.Ok(new GetConversationResponse(
            c.Id,
            c.Title,
            c.CreatedAt,
            c.UpdatedAt,
            messages,
            c.TripContext is null ? null : ChatSseWriter.ToResponse(c.TripContext)));
    }

    private static async Task StreamMessageAsync(
        Guid id,
        SendMessageRequest request,
        HttpContext httpContext,
        SendMessageStreamHandler handler,
        IGuestContext guestContext,
        IProblemDetailsService problemDetailsService,
        ILoggerFactory loggerFactory,
        CancellationToken ct)
    {
        var stopwatch = Stopwatch.StartNew();
        var requestId = httpContext.Request.Headers["X-Request-Id"].FirstOrDefault() ?? httpContext.TraceIdentifier;

        var startResult = await handler.HandleAsync(id, request.Content, requestId, ct);
        if (startResult.IsFailure)
        {
            var statusCode = startResult.Error.Code switch
            {
                "CONVERSATION_NOT_FOUND" => StatusCodes.Status404NotFound,
                "GUEST_SESSION_REQUIRED" => StatusCodes.Status401Unauthorized,
                _ => StatusCodes.Status400BadRequest,
            };

            httpContext.Response.StatusCode = statusCode;
            await problemDetailsService.TryWriteAsync(new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails =
                {
                    Status = statusCode,
                    Title = startResult.Error.Message,
                    Extensions = { ["code"] = startResult.Error.Code },
                },
            });
            return;
        }

        httpContext.Response.StatusCode = StatusCodes.Status200OK;
        httpContext.Response.ContentType = "text/event-stream; charset=utf-8";
        httpContext.Response.Headers.CacheControl = "no-cache";
        httpContext.Response.Headers["X-Accel-Buffering"] = "no";

        var outcome = "unknown";

        try
        {
            await foreach (var evt in startResult.Value.WithCancellation(ct))
            {
                if (evt is SendMessageStreamEvent.Done)
                {
                    outcome = "done";
                }
                else if (evt is SendMessageStreamEvent.Error error)
                {
                    outcome = error.Code;
                }

                await ChatSseWriter.WriteEventAsync(httpContext.Response, evt, ct);
            }
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            outcome = "disconnected";
        }
        finally
        {
            var logger = loggerFactory.CreateLogger(typeof(ConversationsEndpoints));
            if (logger.IsEnabled(LogLevel.Information))
            {
                LogStreamCompleted(
                    logger,
                    id,
                    guestContext.GuestId,
                    handler.LastMessageCount,
                    handler.LastContextIntent,
                    handler.LastContextStatus,
                    handler.LastMissingCount,
                    outcome,
                    stopwatch.ElapsedMilliseconds);
            }
        }
    }

    private static IResult ToProblemResult(Shared.Kernel.Error error)
    {
        var statusCode = error.Code switch
        {
            "CONVERSATION_NOT_FOUND" => StatusCodes.Status404NotFound,
            "GUEST_SESSION_REQUIRED" => StatusCodes.Status401Unauthorized,
            _ => StatusCodes.Status400BadRequest,
        };

        return Results.Problem(
            statusCode: statusCode,
            title: error.Message,
            extensions: new Dictionary<string, object?> { ["code"] = error.Code });
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Conversation stream completed conversationId={ConversationId} guestId={GuestId} messageCount={MessageCount} intent={Intent} contextStatus={ContextStatus} missingCount={MissingCount} outcome={Outcome} durationMs={DurationMs}")]
    private static partial void LogStreamCompleted(
        ILogger logger,
        Guid conversationId,
        Guid? guestId,
        int messageCount,
        string intent,
        string contextStatus,
        int missingCount,
        string outcome,
        long durationMs);
}
