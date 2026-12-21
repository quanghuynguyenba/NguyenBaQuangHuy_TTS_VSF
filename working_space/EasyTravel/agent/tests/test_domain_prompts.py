"""Unit tests for versioned prompts."""

from easytravel_agent.domain.prompts import (
    EASYTRAVEL_CHAT_SYSTEM_PROMPT_V1,
    TRIP_CONTEXT_EXTRACTION_PROMPT_V1,
    build_chat_system_prompt,
)
from easytravel_agent.domain.trip_context import TripContext


def test_build_prompt_without_context_is_v1() -> None:
    assert build_chat_system_prompt(None) == EASYTRAVEL_CHAT_SYSTEM_PROMPT_V1


def test_build_prompt_with_context_contains_slots_and_length_hint() -> None:
    ctx = TripContext(
        destination="Hà Nội",
        duration_days=2,
        budget_vnd=3_000_000,
        party_type="solo",
        party_size=1,
        status="ready",
    )
    prompt = build_chat_system_prompt(ctx)
    assert prompt.startswith(EASYTRAVEL_CHAT_SYSTEM_PROMPT_V1)
    assert "Hà Nội" in prompt
    assert "2 ngày" in prompt
    assert "3.000.000 ₫" in prompt
    assert "3000 ký tự" in prompt


def test_extraction_prompt_mentions_slots_and_null_rule() -> None:
    assert "destination_raw" in TRIP_CONTEXT_EXTRACTION_PROMPT_V1
    assert "duration_days" in TRIP_CONTEXT_EXTRACTION_PROMPT_V1
    assert "budget_vnd" in TRIP_CONTEXT_EXTRACTION_PROMPT_V1
    assert "null" in TRIP_CONTEXT_EXTRACTION_PROMPT_V1
