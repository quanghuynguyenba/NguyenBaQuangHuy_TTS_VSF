"""Unit tests for domain chat validation rules."""

import pytest

from easytravel_agent.domain.chat import (
    MAX_CONTENT_LENGTH,
    MAX_MESSAGES,
    ChatMessage,
    InvalidChatRequestError,
    validate_messages,
)


def test_validate_messages_accepts_valid_conversation() -> None:
    validate_messages(
        [
            ChatMessage(role="user", content="Xin chào"),
            ChatMessage(role="assistant", content="Chào bạn"),
            ChatMessage(role="user", content="Gợi ý Hà Nội"),
        ]
    )


def test_validate_messages_rejects_empty_list() -> None:
    with pytest.raises(InvalidChatRequestError):
        validate_messages([])


def test_validate_messages_rejects_over_max_messages() -> None:
    messages = [ChatMessage(role="user", content="hi") for _ in range(MAX_MESSAGES + 1)]
    with pytest.raises(InvalidChatRequestError):
        validate_messages(messages)


def test_validate_messages_rejects_blank_content() -> None:
    with pytest.raises(InvalidChatRequestError):
        validate_messages([ChatMessage(role="user", content="   ")])


def test_validate_messages_rejects_over_max_content_length() -> None:
    with pytest.raises(InvalidChatRequestError):
        validate_messages([ChatMessage(role="user", content="a" * (MAX_CONTENT_LENGTH + 1))])


def test_validate_messages_rejects_last_message_from_assistant() -> None:
    with pytest.raises(InvalidChatRequestError):
        validate_messages(
            [
                ChatMessage(role="user", content="Xin chào"),
                ChatMessage(role="assistant", content="Chào bạn"),
            ]
        )
