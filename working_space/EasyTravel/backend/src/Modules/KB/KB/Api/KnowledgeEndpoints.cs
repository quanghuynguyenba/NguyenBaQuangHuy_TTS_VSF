using KB.Application.Knowledge;
using KB.Domain;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Shared.Kernel;

namespace KB.Api;

public sealed record KnowledgeSearchRequest(string? Query, int? TopK);

public sealed record KnowledgeSearchResponse(IReadOnlyList<KnowledgeResult> Results);

public static class KnowledgeEndpoints
{
    public const int DefaultTopK = 5;

    public static RouteGroupBuilder MapKnowledgeEndpoints(this RouteGroupBuilder group)
    {
        group.MapPost("/search", SearchAsync);
        return group;
    }

    private static async Task<IResult> SearchAsync(
        KnowledgeSearchRequest? request,
        SearchKnowledgeHandler handler,
        CancellationToken ct)
    {
        if (request is null)
        {
            return ToProblem(KbErrors.InvalidInput);
        }

        var topK = request.TopK ?? DefaultTopK;
        var result = await handler.HandleAsync(request.Query, topK, ct);
        return result.IsSuccess
            ? Results.Ok(new KnowledgeSearchResponse(result.Value))
            : ToProblem(result.Error);
    }

    private static IResult ToProblem(Error error)
    {
        var status = error.Code switch
        {
            "INVALID_INPUT" => StatusCodes.Status400BadRequest,
            "KB_SEARCH_UNAVAILABLE" => StatusCodes.Status503ServiceUnavailable,
            _ => StatusCodes.Status500InternalServerError,
        };

        return Results.Problem(
            title: error.Message,
            statusCode: status,
            extensions: new Dictionary<string, object?>
            {
                ["code"] = error.Code,
            });
    }
}
