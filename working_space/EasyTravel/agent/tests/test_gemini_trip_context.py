"""Unit tests for GeminiTripContextExtractor using a fake SDK client."""

import asyncio
from types import SimpleNamespace
from typing import Any

import pytest
from google.genai import errors as genai_errors

from easytravel_agent.adapters.gemini_trip_context import GeminiTripContextExtractor
from easytravel_agent.domain.chat import ChatDomainError, ChatMessage, LLMUnavailableError
from easytravel_agent.domain.prompts import TRIP_CONTEXT_EXTRACTION_PROMPT_V1


class _FakeModels:
    def __init__(self, text: str | None = None, exc: Exception | None = None) -> None:
        self._text = text
        self._exc = exc
        self.last_kwargs: dict[str, Any] = {}

    async def generate_content(self, **kwargs: Any) -> Any:
        self.last_kwargs = kwargs
        if self._exc is not None:
            raise self._exc
        return SimpleNamespace(text=self._text)


def _client(models: _FakeModels) -> Any:
    return SimpleNamespace(aio=SimpleNamespace(models=models))


def test_parses_structured_json() -> None:
    models = _FakeModels(
        text='{"intent":"plan_trip","destination_raw":"Hà Nội","duration_days":2,'
        '"budget_vnd":3000000,"party_type":"solo","party_size":1}'
    )
    extractor = GeminiTripContextExtractor(
        api_key="fake", model="gemini-test", client=_client(models)
    )
    result = asyncio.run(extractor.extract([ChatMessage(role="user", content="hi")], None))
    assert result.intent == "plan_trip"
    assert result.destination_raw == "Hà Nội"
    assert result.budget_vnd == 3_000_000


def test_sends_extraction_prompt_and_json_mime_type() -> None:
    models = _FakeModels(text='{"intent":"general"}')
    extractor = GeminiTripContextExtractor(
        api_key="fake", model="gemini-test", client=_client(models)
    )
    asyncio.run(extractor.extract([ChatMessage(role="user", content="hi")], None))
    config = models.last_kwargs["config"]
    assert config.system_instruction == TRIP_CONTEXT_EXTRACTION_PROMPT_V1
    assert config.response_mime_type == "application/json"


def test_limits_history_to_10_messages() -> None:
    models = _FakeModels(text='{"intent":"general"}')
    extractor = GeminiTripContextExtractor(
        api_key="fake", model="gemini-test", client=_client(models)
    )
    messages = [ChatMessage(role="user", content=f"m{i}") for i in range(15)]
    asyncio.run(extractor.extract(messages, None))
    assert len(models.last_kwargs["contents"]) == 10


def test_invalid_json_raises_domain_error() -> None:
    models = _FakeModels(text="{not-json")
    extractor = GeminiTripContextExtractor(
        api_key="fake", model="gemini-test", client=_client(models)
    )
    with pytest.raises(ChatDomainError) as exc_info:
        asyncio.run(extractor.extract([ChatMessage(role="user", content="hi")], None))
    assert exc_info.value.code == "INTERNAL"


def test_api_error_maps_to_unavailable() -> None:
    models = _FakeModels(exc=genai_errors.APIError(503, {"error": {"message": "down"}}))
    extractor = GeminiTripContextExtractor(
        api_key="fake", model="gemini-test", client=_client(models)
    )
    with pytest.raises(LLMUnavailableError):
        asyncio.run(extractor.extract([ChatMessage(role="user", content="hi")], None))
