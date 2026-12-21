using Shared.Kernel;

namespace Conversations.Domain;

public static class ConversationErrors
{
    public static readonly Error InvalidMessage = new(
        "INVALID_MESSAGE",
        "Nội dung tin nhắn không được rỗng và không vượt quá 4000 ký tự.");

    public static readonly Error NotFound = new(
        "CONVERSATION_NOT_FOUND",
        "Không tìm thấy cuộc trò chuyện.");

    public static readonly Error InvalidTripContext = new(
        "INVALID_TRIP_CONTEXT",
        "Thông tin ngữ cảnh chuyến đi không hợp lệ.");
}
