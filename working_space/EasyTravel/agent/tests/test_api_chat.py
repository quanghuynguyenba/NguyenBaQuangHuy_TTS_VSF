"""API and shared fixture contract tests for POST /v1/chat/stream."""

import asyncio
import logging
from collections.abc import AsyncIterator, Sequence
from pathlib import Path

import pytest
from fastapi.testclient import TestClient
from pydantic import SecretStr

from easytravel_agent.adapters.fake_trip_context import FakeTripContextExtractor
from easytravel_agent.api.app import create_app
from easytravel_agent.config.settings import Settings
from easytravel_agent.domain.chat import MAX_CONTENT_LENGTH, MAX_MESSAGES, ChatMessage
from easytravel_agent.domain.trip_context import ExtractionResult

REPO_ROOT = Path(__file__).resolve().parents[2]
FIXTURES_DIR = REPO_ROOT / "contracts" / "agent" / "v1"
TOKEN = "test-internal-token"


def _make_client(timeout_seconds: float = 10.0) -> TestClient:
    settings = Settings(
        _env_file=None,  # type: ignore[call-arg]
        llm_provider="fake",
        internal_token=SecretStr(TOKEN),
        llm_timeout_seconds=timeout_seconds,
    )
    return TestClient(
        create_app(
            settings=settings,
            trip_context_extractor=FakeTripContextExtractor(
                fixed_result=ExtractionResult(intent="general")
            ),
        )
    )


def test_chat_stream_matches_shared_contract_fixture() -> None:
    client = _make_client()
    request_body = (FIXTURES_DIR / "chat-request.json").read_text(encoding="utf-8")
    expected_sse = (FIXTURES_DIR / "chat-stream-ok.sse").read_text(encoding="utf-8")

    response = client.post(
        "/v1/chat/stream",
        content=request_body,
        headers={
            "Content-Type": "application/json",
            "X-Internal-Token": TOKEN,
            "X-Request-Id": "req-contract-1",
        },
    )

    assert response.status_code == 200
    assert response.headers["content-type"].startswith("text/event-stream")
    assert response.text == expected_sse


def test_chat_stream_rejects_missing_or_invalid_token() -> None:
    client = _make_client()
    request_body = (FIXTURES_DIR / "chat-request.json").read_text(encoding="utf-8")

    r_missing = client.post(
        "/v1/chat/stream",
        content=request_body,
        headers={"Content-Type": "application/json"},
    )
    r_wrong = client.post(
        "/v1/chat/stream",
        content=request_body,
        headers={"Content-Type": "application/json", "X-Internal-Token": "wrong"},
    )

    assert r_missing.status_code == 401
    assert r_wrong.status_code == 401


def test_chat_stream_rejects_invalid_payload_with_422() -> None:
    client = _make_client()
    headers = {"X-Internal-Token": TOKEN}

    r_empty = client.post(
        "/v1/chat/stream",
        json={"conversationId": "00000000-0000-0000-0000-000000000001", "messages": []},
        headers=headers,
    )
    r_last_assistant = client.post(
        "/v1/chat/stream",
        json={
            "conversationId": "00000000-0000-0000-0000-000000000001",
            "messages": [{"role": "assistant", "content": "hi"}],
        },
        headers=headers,
    )

    assert r_empty.status_code == 422
    assert r_last_assistant.status_code == 422
    for response in (r_empty, r_last_assistant):
        body = response.json()
        assert body["code"] == "INVALID_REQUEST"
        assert body["retryable"] is False
        assert "Traceback" not in response.text
        assert TOKEN not in response.text


def test_chat_stream_does_not_log_message_content_or_token(
    caplog: pytest.LogCaptureFixture,
) -> None:
    client = _make_client()
    secret_content = "SUPER_PRIVATE_TRIP_DETAIL_12345"

    with caplog.at_level(logging.INFO):
        response = client.post(
            "/v1/chat/stream",
            json={
                "conversationId": "00000000-0000-0000-0000-000000000001",
                "locale": "vi-VN",
                "messages": [{"role": "user", "content": secret_content}],
            },
            headers={"X-Internal-Token": TOKEN, "X-Request-Id": "req-log-test"},
        )

    assert response.status_code == 200
    logs = caplog.text
    assert secret_content not in logs
    assert TOKEN not in logs
    assert "req-log-test" in logs
    assert "00000000-0000-0000-0000-000000000001" in logs


def test_chat_stream_passes_versioned_system_prompt_to_llm() -> None:
    from collections.abc import AsyncIterator, Sequence

    from easytravel_agent.domain.chat import ChatMessage
    from easytravel_agent.domain.prompts import EASYTRAVEL_CHAT_SYSTEM_PROMPT_V1

    captured: dict[str, str | None] = {"system_prompt": None}

    class _SpyLLM:
        async def stream(
            self,
            messages: Sequence[ChatMessage],
            system_prompt: str | None = None,
        ) -> AsyncIterator[str]:
            _ = messages
            captured["system_prompt"] = system_prompt
            yield "Chào bạn!"

    settings = Settings(
        _env_file=None,  # type: ignore[call-arg]
        llm_provider="fake",
        internal_token=SecretStr(TOKEN),
    )
    client = TestClient(
        create_app(
            settings=settings,
            llm=_SpyLLM(),
            trip_context_extractor=FakeTripContextExtractor(
                fixed_result=ExtractionResult(intent="general")
            ),
        )
    )
    response = client.post(
        "/v1/chat/stream",
        json={
            "conversationId": "00000000-0000-0000-0000-000000000001",
            "locale": "vi-VN",
            "messages": [{"role": "user", "content": "Hà Nội đi đâu?"}],
        },
        headers={"X-Internal-Token": TOKEN},
    )

    assert response.status_code == 200
    assert captured["system_prompt"] == EASYTRAVEL_CHAT_SYSTEM_PROMPT_V1
    assert "Hà Nội" in EASYTRAVEL_CHAT_SYSTEM_PROMPT_V1
    assert "đặt chỗ" in EASYTRAVEL_CHAT_SYSTEM_PROMPT_V1
    assert "thanh toán" in EASYTRAVEL_CHAT_SYSTEM_PROMPT_V1
    assert "xác minh" in EASYTRAVEL_CHAT_SYSTEM_PROMPT_V1


def test_stream_with_trip_context_matches_fixture() -> None:
    settings = Settings(
        _env_file=None,  # type: ignore[call-arg]
        llm_provider="fake",
        internal_token=SecretStr(TOKEN),
    )
    client = TestClient(create_app(settings=settings))
    request_body = (FIXTURES_DIR / "chat-request-trip-context.json").read_text(encoding="utf-8")
    expected_sse = (FIXTURES_DIR / "chat-stream-context.sse").read_text(encoding="utf-8")

    response = client.post(
        "/v1/chat/stream",
        content=request_body,
        headers={"Content-Type": "application/json", "X-Internal-Token": TOKEN},
    )
    assert response.status_code == 200
    assert response.text == expected_sse


@pytest.mark.parametrize(
    "bad_context",
    [
        {"durationDays": 0},
        {"clarificationRounds": 3},
        {"partyType": "family"},
    ],
)
def test_invalid_trip_context_returns_422(bad_context: dict[str, object]) -> None:
    client = _make_client()
    response = client.post(
        "/v1/chat/stream",
        json=_valid_body(tripContext=bad_context),
        headers=_auth_headers(),
    )
    assert response.status_code == 422


@pytest.mark.parametrize(
    "bad_context",
    [
        {"partyType": "solo", "partySize": 2},
        {"partyType": "solo", "partySize": None},
        {"partyType": "group", "partySize": 1},
        {
            "destination": None,
            "durationDays": 2,
            "budgetVnd": 3_000_000,
            "partyType": "solo",
            "partySize": 1,
            "status": "ready",
        },
        {
            "destination": "Hà Nội",
            "durationDays": 2,
            "budgetVnd": 3_000_000,
            "partyType": "solo",
            "partySize": 1,
            "status": "collecting",
        },
    ],
)
def test_trip_context_cross_field_invariants_return_422(bad_context: dict[str, object]) -> None:
    client = _make_client()
    response = client.post(
        "/v1/chat/stream",
        json=_valid_body(tripContext=bad_context),
        headers=_auth_headers(),
    )
    assert response.status_code == 422


def test_ac1_sample_message_emits_ready_plan_trip_context() -> None:
    settings = Settings(
        _env_file=None,  # type: ignore[call-arg]
        llm_provider="fake",
        internal_token=SecretStr(TOKEN),
    )
    client = TestClient(create_app(settings=settings))
    response = client.post(
        "/v1/chat/stream",
        json=_valid_body(
            messages=[
                {
                    "role": "user",
                    "content": "Cuối tuần đi Hà Nội 2 ngày, ngân sách 3 triệu, đi một mình",
                }
            ]
        ),
        headers=_auth_headers(),
    )
    assert response.status_code == 200
    assert "event: context" in response.text
    assert '"intent":"plan_trip"' in response.text
    assert '"destination":"Hà Nội"' in response.text
    assert '"durationDays":2' in response.text
    assert '"budgetVnd":3000000' in response.text
    assert '"partyType":"solo"' in response.text
    assert '"status":"ready"' in response.text
    assert response.text.index("event: context") < response.text.index("event: delta")


def test_food_question_still_general_without_context_event() -> None:
    settings = Settings(
        _env_file=None,  # type: ignore[call-arg]
        llm_provider="fake",
        internal_token=SecretStr(TOKEN),
    )
    client = TestClient(create_app(settings=settings))
    response = client.post(
        "/v1/chat/stream",
        json=_valid_body(messages=[{"role": "user", "content": "Phở ở Hà Nội có gì ngon?"}]),
        headers=_auth_headers(),
    )
    assert response.status_code == 200
    assert "event: context" not in response.text
    assert "event: delta" in response.text
    assert "event: done" in response.text


def test_group_without_party_size_is_valid() -> None:
    client = _make_client()
    response = client.post(
        "/v1/chat/stream",
        json=_valid_body(
            tripContext={
                "destination": "Hà Nội",
                "durationDays": 2,
                "budgetVnd": None,
                "partyType": "group",
                "partySize": None,
                "clarificationRounds": 1,
                "status": "collecting",
                "assumedSlots": [],
            }
        ),
        headers=_auth_headers(),
    )
    assert response.status_code == 200


def test_missing_trip_context_is_valid() -> None:
    client = _make_client()
    response = client.post("/v1/chat/stream", json=_valid_body(), headers=_auth_headers())
    assert response.status_code == 200


def test_log_does_not_contain_slot_values(caplog: pytest.LogCaptureFixture) -> None:
    settings = Settings(
        _env_file=None,  # type: ignore[call-arg]
        llm_provider="fake",
        internal_token=SecretStr(TOKEN),
    )
    client = TestClient(create_app(settings=settings))
    request_body = (FIXTURES_DIR / "chat-request-trip-context.json").read_text(encoding="utf-8")

    with caplog.at_level(logging.INFO):
        response = client.post(
            "/v1/chat/stream",
            content=request_body,
            headers={"Content-Type": "application/json", "X-Internal-Token": TOKEN},
        )
    assert response.status_code == 200
    assert "3000000" not in caplog.text
    assert "Hà Nội" not in caplog.text
    assert "intent=plan_trip" in caplog.text


def _auth_headers() -> dict[str, str]:
    return {"X-Internal-Token": TOKEN}


def _valid_body(**overrides: object) -> dict[str, object]:
    body: dict[str, object] = {
        "conversationId": "00000000-0000-0000-0000-000000000001",
        "locale": "vi-VN",
        "messages": [{"role": "user", "content": "Gợi ý lịch trình 1 ngày ở Hà Nội"}],
    }
    body.update(overrides)
    return body


def test_health_does_not_require_internal_token() -> None:
    client = _make_client()
    response = client.get("/health")
    assert response.status_code == 200
    assert response.json()["status"] == "ok"


def test_chat_stream_rejects_boundary_validation_with_422() -> None:
    client = _make_client()
    headers = _auth_headers()

    r_blank = client.post(
        "/v1/chat/stream",
        json=_valid_body(messages=[{"role": "user", "content": "   "}]),
        headers=headers,
    )
    r_too_long = client.post(
        "/v1/chat/stream",
        json=_valid_body(messages=[{"role": "user", "content": "a" * (MAX_CONTENT_LENGTH + 1)}]),
        headers=headers,
    )
    r_too_many = client.post(
        "/v1/chat/stream",
        json=_valid_body(
            messages=[{"role": "user", "content": "hi"} for _ in range(MAX_MESSAGES + 1)]
        ),
        headers=headers,
    )

    assert r_blank.status_code == 422
    assert r_too_long.status_code == 422
    assert r_too_many.status_code == 422
    for response in (r_blank, r_too_long, r_too_many):
        assert "Traceback" not in response.text
        assert TOKEN not in response.text


def test_chat_stream_accepts_max_content_length_and_max_messages() -> None:
    client = _make_client()
    headers = _auth_headers()

    r_max_content = client.post(
        "/v1/chat/stream",
        json=_valid_body(messages=[{"role": "user", "content": "a" * MAX_CONTENT_LENGTH}]),
        headers=headers,
    )
    r_max_messages = client.post(
        "/v1/chat/stream",
        json=_valid_body(messages=[{"role": "user", "content": "hi"} for _ in range(MAX_MESSAGES)]),
        headers=headers,
    )

    assert r_max_content.status_code == 200
    assert r_max_messages.status_code == 200
    assert "event: done" in r_max_content.text
    assert "event: done" in r_max_messages.text


def test_unauthorized_request_does_not_call_llm() -> None:
    class _CountingLLM:
        def __init__(self) -> None:
            self.calls = 0

        async def stream(
            self,
            messages: Sequence[ChatMessage],
            system_prompt: str | None = None,
        ) -> AsyncIterator[str]:
            self.calls += 1
            yield "should-not-run"

    llm = _CountingLLM()
    settings = Settings(
        _env_file=None,  # type: ignore[call-arg]
        llm_provider="fake",
        internal_token=SecretStr(TOKEN),
    )
    client = TestClient(create_app(settings=settings, llm=llm))

    response = client.post("/v1/chat/stream", json=_valid_body())

    assert response.status_code == 401
    assert llm.calls == 0
    assert "Traceback" not in response.text
    assert TOKEN not in response.text


def test_missing_token_with_invalid_json_returns_401() -> None:
    client = _make_client()
    response = client.post(
        "/v1/chat/stream",
        content=b"{not-json",
        headers={"Content-Type": "application/json"},
    )
    assert response.status_code == 401
    assert "Traceback" not in response.text
    assert TOKEN not in response.text


def test_api_emits_llm_timeout_error_event() -> None:
    class _SlowLLM:
        async def stream(
            self,
            messages: Sequence[ChatMessage],
            system_prompt: str | None = None,
        ) -> AsyncIterator[str]:
            await asyncio.sleep(2)
            yield "late"

    settings = Settings(
        _env_file=None,  # type: ignore[call-arg]
        llm_provider="fake",
        internal_token=SecretStr(TOKEN),
        llm_timeout_seconds=0.05,
    )
    client = TestClient(
        create_app(
            settings=settings,
            llm=_SlowLLM(),
            trip_context_extractor=FakeTripContextExtractor(
                fixed_result=ExtractionResult(intent="general")
            ),
        )
    )
    response = client.post("/v1/chat/stream", json=_valid_body(), headers=_auth_headers())

    assert response.status_code == 200
    assert "event: error" in response.text
    assert "LLM_TIMEOUT" in response.text
    assert "event: done" not in response.text


def test_api_emits_timeout_after_partial_delta_without_done() -> None:
    class _PartialThenHangLLM:
        async def stream(
            self,
            messages: Sequence[ChatMessage],
            system_prompt: str | None = None,
        ) -> AsyncIterator[str]:
            yield "Đang "
            await asyncio.sleep(5)

    settings = Settings(
        _env_file=None,  # type: ignore[call-arg]
        llm_provider="fake",
        internal_token=SecretStr(TOKEN),
        llm_timeout_seconds=0.2,
    )
    client = TestClient(
        create_app(
            settings=settings,
            llm=_PartialThenHangLLM(),
            trip_context_extractor=FakeTripContextExtractor(
                fixed_result=ExtractionResult(intent="general")
            ),
        )
    )
    response = client.post("/v1/chat/stream", json=_valid_body(), headers=_auth_headers())

    assert response.status_code == 200
    assert "event: delta" in response.text
    assert "Đang " in response.text
    assert "LLM_TIMEOUT" in response.text
    assert "event: done" not in response.text


def test_api_maps_unexpected_llm_error_without_leaking_details(
    caplog: pytest.LogCaptureFixture,
) -> None:
    class _BoomLLM:
        async def stream(
            self,
            messages: Sequence[ChatMessage],
            system_prompt: str | None = None,
        ) -> AsyncIterator[str]:
            raise RuntimeError("SECRET_INTERNAL_DETAIL")
            yield "unreachable"

    settings = Settings(
        _env_file=None,  # type: ignore[call-arg]
        llm_provider="fake",
        internal_token=SecretStr(TOKEN),
    )
    client = TestClient(
        create_app(
            settings=settings,
            llm=_BoomLLM(),
            trip_context_extractor=FakeTripContextExtractor(
                fixed_result=ExtractionResult(intent="general")
            ),
        )
    )

    with caplog.at_level(logging.INFO):
        response = client.post("/v1/chat/stream", json=_valid_body(), headers=_auth_headers())

    assert response.status_code == 200
    assert "INTERNAL" in response.text
    assert "SECRET_INTERNAL_DETAIL" not in response.text
    assert "SECRET_INTERNAL_DETAIL" not in caplog.text
    assert "RuntimeError" in caplog.text
    assert "Traceback" not in response.text
