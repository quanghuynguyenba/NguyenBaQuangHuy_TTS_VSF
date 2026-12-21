using System.ComponentModel.DataAnnotations;

namespace Conversations.Application;

public sealed class ConversationOptions
{
    public const string SectionName = "Conversations";

    [Range(1, 50)]
    public int HistoryWindowSize { get; init; } = 20;
}
