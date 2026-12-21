using System.Net;

namespace Host.Tests;

public sealed class StubAgentHandler : HttpMessageHandler
{
    public Func<CancellationToken, Task<HttpResponseMessage>> Responder { get; set; } =
        _ => Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK));

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken)
    {
        return Responder(cancellationToken);
    }
}
