"""Unit tests for HttpKnowledgeAdapter and KB prompt formatting."""

import asyncio
import json
from datetime import date

import httpx
import pytest

from easytravel_agent.adapters.fake_knowledge import FakeKnowledgeAdapter
from easytravel_agent.adapters.fake_llm import FakeLLMAdapter
from easytravel_agent.adapters.fake_trip_context import FakeTripContextExtractor
from easytravel_agent.adapters.http_knowledge import HttpKnowledgeAdapter
from easytravel_agent.domain.chat import ChatDomainError, ChatMessage
from easytravel_agent.domain.knowledge import KnowledgeSnippet
from easytravel_agent.domain.prompts import (
    EASYTRAVEL_CHAT_SYSTEM_PROMPT_V1,
    build_chat_system_prompt,
)
from easytravel_agent.domain.trip_context import ExtractionResult
from easytravel_agent.graph.trip_turn import run_trip_turn
from easytravel_agent.ports.knowledge import KnowledgeError


def test_http_knowledge_adapter_sends_token_and_maps_results() -> None:
    captured_headers: dict[str, str] = {}

    def handler(request: httpx.Request) -> httpx.Response:
        captured_headers.update(dict(request.headers))
        assert request.url.path == "/internal/kb/search"
        body = json.loads(request.content.decode("utf-8"))
        assert body == {"query": "Văn Miếu", "topK": 5}
        return httpx.Response(
            200,
            json={
                "results": [
                    {
                        "placeSlug": "van-mieu-quoc-tu-giam",
                        "placeName": "Văn Miếu – Quốc Tử Giám",
                        "sourceType": "place",
                        "title": None,
                        "content": "Mở cửa 08:00-17:00",
                        "verificationStatus": "verified",
                        "verifiedAt": "2026-12-15",
                        "sourceUrls": ["https://example.com"],
                        "score": 0.9,
                    }
                ]
            },
        )

    async def _run() -> list[KnowledgeSnippet]:
        adapter = HttpKnowledgeAdapter(
            base_url="http://product.test",
            internal_token="secret-tok",
            transport=httpx.MockTransport(handler),
        )
        try:
            return await adapter.search("Văn Miếu", 5)
        finally:
            await adapter.aclose()

    results = asyncio.run(_run())
    assert captured_headers.get("x-internal-token") == "secret-tok"
    assert len(results) == 1
    assert results[0].verified is True
    assert results[0].verified_at == date(2026, 12, 15)


def test_http_knowledge_adapter_raises_on_503() -> None:
    async def _run() -> None:
        adapter = HttpKnowledgeAdapter(
            base_url="http://product.test",
            internal_token="secret-tok",
            transport=httpx.MockTransport(lambda _: httpx.Response(503)),
        )
        try:
            with pytest.raises(KnowledgeError):
                await adapter.search("Văn Miếu", 5)
        finally:
            await adapter.aclose()

    asyncio.run(_run())


def test_prompt_labels_verified_and_unverified_snippets() -> None:
    assert build_chat_system_prompt(None, ()) == EASYTRAVEL_CHAT_SYSTEM_PROMPT_V1

    snippets = [
        KnowledgeSnippet(
            place_name="Văn Miếu",
            source_type="place",
            title=None,
            content="58 Quốc Tử Giám",
            verified=True,
            verified_at=date(2026, 12, 15),
            source_urls=(),
            score=0.9,
        ),
        KnowledgeSnippet(
            place_name="Phố cổ",
            source_type="narration",
            title="36 phố phường",
            content="Khu dân cư lâu đời",
            verified=False,
            verified_at=None,
            source_urls=(),
            score=0.8,
        ),
    ]
    prompt = build_chat_system_prompt(None, snippets)
    assert "[Đã xác minh 15/12/2026]" in prompt
    assert "[Chưa xác minh — tham khảo]" in prompt
    assert "(tham khảo — cần kiểm tra tại chỗ)" in prompt


def test_general_turn_queries_kb_and_degrades_on_error() -> None:
    kb = FakeKnowledgeAdapter(raise_error=KnowledgeError("http_503"))
    llm = FakeLLMAdapter()
    extractor = FakeTripContextExtractor(fixed_result=ExtractionResult(intent="general"))

    async def _run() -> list[object]:
        return [
            evt
            async for evt in run_trip_turn(
                llm,
                extractor,
                [ChatMessage(role="user", content="Văn Miếu mở cửa mấy giờ?")],
                None,
                llm_timeout_seconds=5,
                extraction_timeout_seconds=5,
                knowledge=kb,
                kb_timeout_seconds=2,
            )
        ]

    events = asyncio.run(_run())
    assert kb.queries == ["Văn Miếu mở cửa mấy giờ?"]
    assert any(evt.__class__.__name__ == "DoneEvent" for evt in events)


def test_plan_trip_turn_does_not_query_knowledge() -> None:
    kb = FakeKnowledgeAdapter()
    llm = FakeLLMAdapter()
    extractor = FakeTripContextExtractor(
        fixed_result=ExtractionResult(intent="plan_trip", destination_raw="Hà Nội")
    )

    async def _run() -> list[object]:
        return [
            evt
            async for evt in run_trip_turn(
                llm,
                extractor,
                [ChatMessage(role="user", content="Mình muốn lên lịch trình đi chơi")],
                None,
                llm_timeout_seconds=5,
                extraction_timeout_seconds=5,
                knowledge=kb,
                kb_timeout_seconds=2,
            )
        ]

    events = asyncio.run(_run())
    assert kb.queries == []
    assert any(evt.__class__.__name__ == "ContextEvent" for evt in events)


def test_extraction_failure_branch_still_uses_knowledge() -> None:
    kb = FakeKnowledgeAdapter()
    llm = FakeLLMAdapter()
    extractor = FakeTripContextExtractor(
        raise_error=ChatDomainError("INTERNAL", "extract failed", retryable=False)
    )

    async def _run() -> list[object]:
        return [
            evt
            async for evt in run_trip_turn(
                llm,
                extractor,
                [ChatMessage(role="user", content="Văn Miếu mở cửa mấy giờ?")],
                None,
                llm_timeout_seconds=5,
                extraction_timeout_seconds=5,
                knowledge=kb,
                kb_timeout_seconds=2,
            )
        ]

    events = asyncio.run(_run())
    assert kb.queries == ["Văn Miếu mở cửa mấy giờ?"]
    assert any(evt.__class__.__name__ == "DoneEvent" for evt in events)
