"""Deterministic fake LLM adapter for local dev and contract tests."""

from collections.abc import AsyncIterator, Sequence

from easytravel_agent.domain.chat import ChatMessage

DEFAULT_FAKE_RESPONSE = "Xin chào! Đây là phản hồi mẫu từ Easy Travel."


class FakeLLMAdapter:
    """Streams a deterministic response word-by-word without network calls."""

    def __init__(self, response_text: str = DEFAULT_FAKE_RESPONSE) -> None:
        self._response_text = response_text

    async def stream(
        self,
        messages: Sequence[ChatMessage],
        system_prompt: str | None = None,
    ) -> AsyncIterator[str]:
        _ = (messages, system_prompt)
        words = self._response_text.split(" ")
        for index, word in enumerate(words):
            suffix = " " if index < len(words) - 1 else ""
            yield f"{word}{suffix}"
