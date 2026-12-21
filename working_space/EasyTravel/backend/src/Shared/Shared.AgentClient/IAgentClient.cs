namespace Shared.AgentClient;

public interface IAgentClient
{
    IAsyncEnumerable<AgentStreamEvent> StreamChatAsync(
        AgentChatRequest request,
        string? requestId = null,
        CancellationToken cancellationToken = default);
}
