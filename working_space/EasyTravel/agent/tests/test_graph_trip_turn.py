"""Unit tests for graph.trip_turn.run_trip_turn."""

import asyncio
from collections.abc import AsyncIterator, Sequence

from easytravel_agent.adapters.fake_trip_context import FakeTripContextExtractor
from easytravel_agent.domain.chat import (
    ChatMessage,
    ContextEvent,
    DeltaEvent,
    DoneEvent,
    ErrorEvent,
    LLMTimeoutError,
    LLMUnavailableError,
    StreamEvent,
)
from easytravel_agent.domain.prompts import EASYTRAVEL_CHAT_SYSTEM_PROMPT_V1
from easytravel_agent.domain.trip_context import ExtractionResult, TripContext
from easytravel_agent.graph.trip_turn import run_trip_turn


class _SpyLLM:
    def __init__(self, chunks: list[str] | None = None, exc: Exception | None = None) -> None:
        self.calls = 0
        self.last_system_prompt: str | None = None
        self._chunks = chunks if chunks is not None else ["OK"]
        self._exc = exc

    async def stream(
        self,
        messages: Sequence[ChatMessage],
        system_prompt: str | None = None,
    ) -> AsyncIterator[str]:
        _ = messages
        self.calls += 1
        self.last_system_prompt = system_prompt
        if self._exc is not None:
            raise self._exc
        for c in self._chunks:
            yield c


def _run(coro: AsyncIterator[StreamEvent]) -> list[StreamEvent]:
    async def collect() -> list[StreamEvent]:
        return [e async for e in coro]

    return asyncio.run(collect())


def test_full_slots_emits_ready_context_then_preface_then_llm() -> None:
    llm = _SpyLLM(chunks=["Gợi ý ", "nhé."])
    extractor = FakeTripContextExtractor(
        fixed_result=ExtractionResult(
            intent="plan_trip",
            destination_raw="Hà Nội",
            duration_days=2,
            budget_vnd=3_000_000,
            party_type="solo",
            party_size=1,
        )
    )
    events = _run(
        run_trip_turn(
            llm,
            extractor,
            [ChatMessage(role="user", content="x")],
            None,
            llm_timeout_seconds=5,
            extraction_timeout_seconds=5,
        )
    )
    assert isinstance(events[0], ContextEvent)
    assert events[0].trip_context.status == "ready"
    assert isinstance(events[1], DeltaEvent)
    assert "Thông tin chuyến đi: Hà Nội" in events[1].text
    assert isinstance(events[-1], DoneEvent)
    assert llm.calls == 1


def test_missing_slots_asks_once_without_calling_llm() -> None:
    llm = _SpyLLM()
    extractor = FakeTripContextExtractor(
        fixed_result=ExtractionResult(intent="plan_trip", destination_raw="Hà Nội")
    )
    events = _run(
        run_trip_turn(
            llm,
            extractor,
            [ChatMessage(role="user", content="đi Hà Nội")],
            None,
            llm_timeout_seconds=5,
            extraction_timeout_seconds=5,
        )
    )
    assert llm.calls == 0
    assert isinstance(events[0], ContextEvent)
    assert events[0].trip_context.status == "collecting"
    assert events[0].trip_context.clarification_rounds == 1
    assert isinstance(events[1], DeltaEvent)
    assert isinstance(events[2], DoneEvent)


def test_second_round_increments_to_two() -> None:
    llm = _SpyLLM()
    prev = TripContext(destination="Hà Nội", clarification_rounds=1, status="collecting")
    extractor = FakeTripContextExtractor(
        fixed_result=ExtractionResult(intent="general", duration_days=2)
    )
    events = _run(
        run_trip_turn(
            llm,
            extractor,
            [ChatMessage(role="user", content="2 ngày")],
            prev,
            llm_timeout_seconds=5,
            extraction_timeout_seconds=5,
        )
    )
    assert llm.calls == 0
    assert isinstance(events[0], ContextEvent)
    assert events[0].trip_context.clarification_rounds == 2
    assert isinstance(events[1], DeltaEvent)
    assert "Nếu chưa chắc" in events[1].text


def test_after_two_rounds_applies_defaults_and_never_asks_third_time() -> None:
    llm = _SpyLLM(chunks=["Lịch trình gợi ý."])
    prev = TripContext(
        destination="Hà Nội", duration_days=2, clarification_rounds=2, status="collecting"
    )
    extractor = FakeTripContextExtractor(fixed_result=ExtractionResult(intent="general"))
    events = _run(
        run_trip_turn(
            llm,
            extractor,
            [ChatMessage(role="user", content="ok")],
            prev,
            llm_timeout_seconds=5,
            extraction_timeout_seconds=5,
        )
    )
    assert llm.calls == 1
    assert isinstance(events[0], ContextEvent)
    assert events[0].trip_context.status == "ready"
    assert "budget" in events[0].trip_context.assumed_slots
    assert "party" in events[0].trip_context.assumed_slots
    assert isinstance(events[1], DeltaEvent)
    assert "Giả định:" in events[1].text


def test_unsupported_destination_asks_with_pilot_note() -> None:
    llm = _SpyLLM()
    extractor = FakeTripContextExtractor(
        fixed_result=ExtractionResult(intent="plan_trip", destination_raw="Đà Lạt")
    )
    events = _run(
        run_trip_turn(
            llm,
            extractor,
            [ChatMessage(role="user", content="đi Đà Lạt")],
            None,
            llm_timeout_seconds=5,
            extraction_timeout_seconds=5,
        )
    )
    assert llm.calls == 0
    assert isinstance(events[1], DeltaEvent)
    assert events[1].text.startswith("Hiện Easy Travel mới hỗ trợ lịch trình ở Hà Nội.")


def test_general_without_previous_has_no_context_event_and_v1_prompt() -> None:
    llm = _SpyLLM(chunks=["Phở ngon."])
    extractor = FakeTripContextExtractor(fixed_result=ExtractionResult(intent="general"))
    events = _run(
        run_trip_turn(
            llm,
            extractor,
            [ChatMessage(role="user", content="Phở ngon không?")],
            None,
            llm_timeout_seconds=5,
            extraction_timeout_seconds=5,
        )
    )
    assert not any(isinstance(e, ContextEvent) for e in events)
    assert llm.last_system_prompt == EASYTRAVEL_CHAT_SYSTEM_PROMPT_V1


def test_general_with_previous_reemits_context_without_incrementing() -> None:
    llm = _SpyLLM()
    prev = TripContext(destination="Hà Nội", clarification_rounds=1, status="collecting")
    extractor = FakeTripContextExtractor(fixed_result=ExtractionResult(intent="general"))
    events = _run(
        run_trip_turn(
            llm,
            extractor,
            [ChatMessage(role="user", content="Cảm ơn")],
            prev,
            llm_timeout_seconds=5,
            extraction_timeout_seconds=5,
        )
    )
    assert isinstance(events[0], ContextEvent)
    assert events[0].trip_context.clarification_rounds == 1
    assert llm.calls == 1


def test_extraction_timeout_falls_back_to_general() -> None:
    class _SlowExtractor:
        async def extract(
            self,
            messages: Sequence[ChatMessage],
            previous: TripContext | None,
        ) -> ExtractionResult:
            _ = (messages, previous)
            await asyncio.sleep(0.2)
            return ExtractionResult(intent="plan_trip", destination_raw="Đà Lạt")

    llm = _SpyLLM(chunks=["Trả lời."])
    events = _run(
        run_trip_turn(
            llm,
            _SlowExtractor(),
            [ChatMessage(role="user", content="Cuối tuần đi Hà Nội")],
            None,
            llm_timeout_seconds=5,
            extraction_timeout_seconds=0.05,
        )
    )
    assert not any(isinstance(event, ContextEvent) for event in events)
    assert llm.calls == 1
    assert llm.last_system_prompt == EASYTRAVEL_CHAT_SYSTEM_PROMPT_V1
    assert isinstance(events[-1], DoneEvent)


def test_extraction_error_falls_back_to_general_with_previous() -> None:
    llm = _SpyLLM(chunks=["Trả lời."])
    prev = TripContext(destination="Hà Nội", clarification_rounds=1, status="collecting")
    extractor = FakeTripContextExtractor(raise_error=LLMTimeoutError())
    events = _run(
        run_trip_turn(
            llm,
            extractor,
            [ChatMessage(role="user", content="hi")],
            prev,
            llm_timeout_seconds=5,
            extraction_timeout_seconds=5,
        )
    )
    assert isinstance(events[0], ContextEvent)
    assert events[0].intent == "general"
    assert isinstance(events[-1], DoneEvent)


def test_llm_error_after_preface_emits_error_last() -> None:
    llm = _SpyLLM(exc=LLMUnavailableError())
    extractor = FakeTripContextExtractor(
        fixed_result=ExtractionResult(
            intent="plan_trip",
            destination_raw="Hà Nội",
            duration_days=2,
            budget_vnd=3_000_000,
            party_type="solo",
            party_size=1,
        )
    )
    events = _run(
        run_trip_turn(
            llm,
            extractor,
            [ChatMessage(role="user", content="x")],
            None,
            llm_timeout_seconds=5,
            extraction_timeout_seconds=5,
        )
    )
    assert isinstance(events[0], ContextEvent)
    assert isinstance(events[-1], ErrorEvent)
    assert events[-1].code == "LLM_UNAVAILABLE"
