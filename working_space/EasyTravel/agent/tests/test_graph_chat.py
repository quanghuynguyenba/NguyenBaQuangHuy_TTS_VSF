"""Unit tests for graph.chat.run_chat."""

import asyncio
from collections.abc import AsyncIterator, Sequence

from easytravel_agent.domain.chat import (
    ChatMessage,
    DeltaEvent,
    DoneEvent,
    ErrorEvent,
    LLMUnavailableError,
    StreamEvent,
)
from easytravel_agent.graph.chat import run_chat


class _StubLLM:
    def __init__(
        self,
        chunks: list[str] | None = None,
        delay: float = 0.0,
        exc: Exception | None = None,
    ) -> None:
        self._chunks = chunks or []
        self._delay = delay
        self._exc = exc

    async def stream(
        self,
        messages: Sequence[ChatMessage],
        system_prompt: str | None = None,
    ) -> AsyncIterator[str]:
        _ = (messages, system_prompt)
        if self._delay > 0:
            await asyncio.sleep(self._delay)
        if self._exc is not None:
            raise self._exc
        for chunk in self._chunks:
            yield chunk


def _collect(events_coro: AsyncIterator[StreamEvent]) -> list[StreamEvent]:
    async def inner() -> list[StreamEvent]:
        return [e async for e in events_coro]

    return asyncio.run(inner())


def test_run_chat_emits_deltas_then_done() -> None:
    llm = _StubLLM(chunks=["Xin ", "chào."])
    events = _collect(run_chat(llm, [ChatMessage(role="user", content="hi")], timeout_seconds=5.0))
    assert events == [DeltaEvent("Xin "), DeltaEvent("chào."), DoneEvent("stop")]


def test_run_chat_emits_timeout_error_event() -> None:
    llm = _StubLLM(delay=2.0)
    events = _collect(run_chat(llm, [ChatMessage(role="user", content="hi")], timeout_seconds=0.05))
    assert len(events) == 1
    assert isinstance(events[0], ErrorEvent)
    assert events[0].code == "LLM_TIMEOUT"
    assert events[0].retryable is True


def test_run_chat_maps_domain_error() -> None:
    llm = _StubLLM(exc=LLMUnavailableError())
    events = _collect(run_chat(llm, [ChatMessage(role="user", content="hi")], timeout_seconds=5.0))
    assert len(events) == 1
    assert isinstance(events[0], ErrorEvent)
    assert events[0].code == "LLM_UNAVAILABLE"


def test_run_chat_maps_unexpected_error_to_internal() -> None:
    llm = _StubLLM(exc=RuntimeError("secret details"))
    events = _collect(run_chat(llm, [ChatMessage(role="user", content="hi")], timeout_seconds=5.0))
    assert len(events) == 1
    assert isinstance(events[0], ErrorEvent)
    assert events[0].code == "INTERNAL"
    assert "secret" not in events[0].message


def test_run_chat_emits_timeout_after_partial_delta() -> None:
    class _PartialThenHang:
        async def stream(
            self,
            messages: Sequence[ChatMessage],
            system_prompt: str | None = None,
        ) -> AsyncIterator[str]:
            yield "Đang "
            await asyncio.sleep(5)

    events = _collect(
        run_chat(
            _PartialThenHang(),
            [ChatMessage(role="user", content="hi")],
            timeout_seconds=0.05,
        )
    )
    assert events[0] == DeltaEvent("Đang ")
    assert isinstance(events[-1], ErrorEvent)
    assert events[-1].code == "LLM_TIMEOUT"
    assert not any(isinstance(event, DoneEvent) for event in events)
