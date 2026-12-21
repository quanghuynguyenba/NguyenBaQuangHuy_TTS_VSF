"""Domain models, events, errors, and validation rules for chat."""

from dataclasses import dataclass
from typing import Literal

from easytravel_agent.domain.trip_context import Intent, SlotName, TripContext

MAX_MESSAGES = 50
MAX_CONTENT_LENGTH = 4000

Role = Literal["user", "assistant"]
ErrorCode = Literal["LLM_TIMEOUT", "LLM_UNAVAILABLE", "INVALID_REQUEST", "INTERNAL"]


class ChatDomainError(Exception):
    """Base domain error mapped to SSE error events at graph/api boundaries."""

    def __init__(self, code: ErrorCode, message: str, *, retryable: bool) -> None:
        super().__init__(message)
        self.code: ErrorCode = code
        self.message = message
        self.retryable = retryable


class InvalidChatRequestError(ChatDomainError):
    def __init__(self, message: str) -> None:
        super().__init__("INVALID_REQUEST", message, retryable=False)


class LLMTimeoutError(ChatDomainError):
    def __init__(self, message: str = "Yêu cầu tới trợ lý AI quá thời gian.") -> None:
        super().__init__("LLM_TIMEOUT", message, retryable=True)


class LLMUnavailableError(ChatDomainError):
    def __init__(self, message: str = "Trợ lý AI tạm thời không khả dụng.") -> None:
        super().__init__("LLM_UNAVAILABLE", message, retryable=True)


@dataclass(frozen=True)
class ChatMessage:
    role: Role
    content: str


@dataclass(frozen=True)
class ContextEvent:
    intent: Intent
    trip_context: TripContext
    missing_slots: tuple[SlotName, ...]


@dataclass(frozen=True)
class DeltaEvent:
    text: str


@dataclass(frozen=True)
class DoneEvent:
    finish_reason: str = "stop"


@dataclass(frozen=True)
class ErrorEvent:
    code: ErrorCode
    message: str
    retryable: bool


StreamEvent = ContextEvent | DeltaEvent | DoneEvent | ErrorEvent


def validate_messages(messages: list[ChatMessage]) -> None:
    """Validate chat message constraints defined in contract v1."""
    if len(messages) == 0:
        raise InvalidChatRequestError("Danh sách tin nhắn không được rỗng.")
    if len(messages) > MAX_MESSAGES:
        raise InvalidChatRequestError(f"Số lượng tin nhắn vượt quá giới hạn {MAX_MESSAGES}.")

    for msg in messages:
        if not msg.content or not msg.content.strip():
            raise InvalidChatRequestError("Nội dung tin nhắn không được rỗng.")
        if len(msg.content) > MAX_CONTENT_LENGTH:
            raise InvalidChatRequestError(
                f"Nội dung tin nhắn vượt quá giới hạn {MAX_CONTENT_LENGTH} ký tự."
            )

    if messages[-1].role != "user":
        raise InvalidChatRequestError("Tin nhắn cuối cùng phải từ người dùng.")
