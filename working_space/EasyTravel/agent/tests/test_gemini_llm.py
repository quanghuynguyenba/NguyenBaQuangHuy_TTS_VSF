"""Unit tests for GeminiLLMAdapter using a fake SDK client (no network)."""

import asyncio
import logging
from collections.abc import AsyncIterator
from types import SimpleNamespace
from typing import Any

import pytest
from google.genai import errors as genai_errors

from easytravel_agent.adapters.gemini_llm import GeminiLLMAdapter
from easytravel_agent.domain.chat import (
    ChatDomainError,
    ChatMessage,
    LLMTimeoutError,
    LLMUnavailableError,
)


async def _chunk_gen(texts: list[str | None]) -> AsyncIterator[Any]:
    for text in texts:
        yield SimpleNamespace(text=text)


class _FakeModels:
    def __init__(self, result: Any = None, exc: Exception | None = None) -> None:
        self._result = result
        self._exc = exc
        self.last_kwargs: dict[str, Any] = {}

    async def generate_content_stream(self, **kwargs: Any) -> AsyncIterator[Any]:
        self.last_kwargs = kwargs
        if self._exc is not None:
            raise self._exc
        assert self._result is not None
        return _chunk_gen(self._result)


def _make_client(models: _FakeModels) -> Any:
    return SimpleNamespace(aio=SimpleNamespace(models=models))


def test_gemini_adapter_streams_text_chunks_and_maps_roles() -> None:
    models = _FakeModels(result=["Xin chào ", None, "", "Hà Nội."])
    adapter = GeminiLLMAdapter(
        api_key="fake-key",
        model="gemini-test",
        client=_make_client(models),
    )

    async def collect() -> list[str]:
        return [
            chunk
            async for chunk in adapter.stream(
                [
                    ChatMessage(role="user", content="Hi"),
                    ChatMessage(role="assistant", content="Hello"),
                    ChatMessage(role="user", content="Hà Nội?"),
                ],
                system_prompt="Bạn là trợ lý du lịch.",
            )
        ]

    chunks = asyncio.run(collect())
    assert chunks == ["Xin chào ", "Hà Nội."]
    assert models.last_kwargs["model"] == "gemini-test"
    roles = [c.role for c in models.last_kwargs["contents"]]
    assert roles == ["user", "model", "user"]
    assert models.last_kwargs["config"].system_instruction == "Bạn là trợ lý du lịch."


def test_gemini_adapter_maps_timeout_error() -> None:
    models = _FakeModels(exc=TimeoutError("timed out"))
    adapter = GeminiLLMAdapter(api_key="fake-key", model="gemini-test", client=_make_client(models))

    async def run() -> None:
        async for _ in adapter.stream([ChatMessage(role="user", content="Hi")]):
            pass

    with pytest.raises(LLMTimeoutError):
        asyncio.run(run())


def test_gemini_adapter_maps_api_error_503_to_unavailable() -> None:
    api_error = genai_errors.APIError(503, {"error": {"message": "unavailable"}})
    models = _FakeModels(exc=api_error)
    adapter = GeminiLLMAdapter(api_key="fake-key", model="gemini-test", client=_make_client(models))

    async def run() -> None:
        async for _ in adapter.stream([ChatMessage(role="user", content="Hi")]):
            pass

    with pytest.raises(LLMUnavailableError):
        asyncio.run(run())


def test_gemini_adapter_maps_api_error_504_to_timeout() -> None:
    api_error = genai_errors.APIError(504, {"error": {"message": "timeout"}})
    models = _FakeModels(exc=api_error)
    adapter = GeminiLLMAdapter(api_key="fake-key", model="gemini-test", client=_make_client(models))

    async def run() -> None:
        async for _ in adapter.stream([ChatMessage(role="user", content="Hi")]):
            pass

    with pytest.raises(LLMTimeoutError):
        asyncio.run(run())


def test_gemini_adapter_maps_unexpected_error_to_internal(
    caplog: pytest.LogCaptureFixture,
) -> None:
    models = _FakeModels(exc=RuntimeError("boom-secret-detail"))
    adapter = GeminiLLMAdapter(api_key="fake-key", model="gemini-test", client=_make_client(models))

    async def run() -> None:
        async for _ in adapter.stream([ChatMessage(role="user", content="Hi")]):
            pass

    with caplog.at_level(logging.WARNING), pytest.raises(ChatDomainError) as exc_info:
        asyncio.run(run())
    assert exc_info.value.code == "INTERNAL"
    assert exc_info.value.retryable is False
    assert "RuntimeError" in caplog.text
    assert "boom-secret-detail" not in caplog.text
    assert "fake-key" not in caplog.text
