"""Unit tests for FakeLLMAdapter."""

import asyncio

from easytravel_agent.adapters.fake_llm import DEFAULT_FAKE_RESPONSE, FakeLLMAdapter
from easytravel_agent.domain.chat import ChatMessage


def test_fake_llm_streams_deterministic_words() -> None:
    async def collect() -> list[str]:
        adapter = FakeLLMAdapter()
        return [
            chunk async for chunk in adapter.stream([ChatMessage(role="user", content="Xin chào")])
        ]

    chunks = asyncio.run(collect())
    assert len(chunks) > 1
    assert "".join(chunks) == DEFAULT_FAKE_RESPONSE
