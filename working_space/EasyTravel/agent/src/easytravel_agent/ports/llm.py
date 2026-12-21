"""Port interface for streaming LLM completions."""

from collections.abc import AsyncIterator, Sequence
from typing import Protocol

from easytravel_agent.domain.chat import ChatMessage


class LLMPort(Protocol):
    """Abstract streaming text generation provider."""

    def stream(
        self,
        messages: Sequence[ChatMessage],
        system_prompt: str | None = None,
    ) -> AsyncIterator[str]: ...
