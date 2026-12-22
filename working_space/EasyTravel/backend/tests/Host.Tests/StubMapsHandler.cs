using System.Net;
using System.Text;

namespace Host.Tests;

public sealed class StubMapsHandler : HttpMessageHandler
{
    public List<RecordedRequest> Requests { get; } = [];
    public Func<HttpRequestMessage, HttpResponseMessage>? Respond { get; set; }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        Requests.Add(new RecordedRequest(
            request.RequestUri,
            request.Headers.UserAgent.ToString(),
            request.Headers.AcceptLanguage.ToString()));

        if (Respond is not null)
        {
            return Task.FromResult(Respond(request));
        }

        return Task.FromResult(JsonResponse(HttpStatusCode.OK, """{"status":"ZERO_RESULTS","predictions":[],"results":[],"routes":[]}"""));
    }

    public static HttpResponseMessage JsonResponse(HttpStatusCode status, string json) =>
        new(status)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json"),
        };

    public sealed record RecordedRequest(Uri? Uri, string UserAgent, string AcceptLanguage);
}
