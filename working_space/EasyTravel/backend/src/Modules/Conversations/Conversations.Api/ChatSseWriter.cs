using System.Text.Json;
using Conversations.Application.UseCases;
using Conversations.Domain;
using Microsoft.AspNetCore.Http;

namespace Conversations.Api;

internal static class ChatSseWriter
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public static TripContextResponse ToResponse(TripContext context) =>
        new(
            context.Destination,
            context.DurationDays,
            context.BudgetVnd,
            context.PartyType switch
            {
                PartyType.Solo => "solo",
                PartyType.Group => "group",
                _ => null,
            },
            context.PartySize,
            context.ClarificationRounds,
            context.Status == TripContextStatus.Ready ? "ready" : "collecting",
            context.AssumedSlots);

    public static async Task WriteEventAsync(
        HttpResponse response,
        SendMessageStreamEvent evt,
        CancellationToken ct)
    {
        var (eventName, payload) = evt switch
        {
            SendMessageStreamEvent.Context ctx => (
                "context",
                JsonSerializer.Serialize(
                    new
                    {
                        ctx.Intent,
                        TripContext = ToResponse(ctx.TripContext),
                        ctx.MissingSlots,
                    },
                    JsonOptions)),
            SendMessageStreamEvent.Delta delta => ("delta", JsonSerializer.Serialize(new { delta.Text }, JsonOptions)),
            SendMessageStreamEvent.Done done => ("done", JsonSerializer.Serialize(new { done.MessageId, done.FinishReason }, JsonOptions)),
            SendMessageStreamEvent.Error error => ("error", JsonSerializer.Serialize(new { error.Code, error.Message, error.Retryable }, JsonOptions)),
            _ => ("error", JsonSerializer.Serialize(new { code = "INTERNAL", message = "Lỗi không xác định.", retryable = false }, JsonOptions)),
        };

        await response.WriteAsync($"event: {eventName}\ndata: {payload}\n\n", ct);
        await response.Body.FlushAsync(ct);
    }
}
