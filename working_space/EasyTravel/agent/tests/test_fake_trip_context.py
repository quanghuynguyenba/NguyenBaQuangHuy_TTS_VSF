"""Unit tests for FakeTripContextExtractor."""

import asyncio

import pytest

from easytravel_agent.adapters.fake_trip_context import FakeTripContextExtractor
from easytravel_agent.domain.chat import ChatMessage, LLMTimeoutError
from easytravel_agent.domain.trip_context import ExtractionResult


def test_extracts_full_context_from_sample() -> None:
    extractor = FakeTripContextExtractor()
    result = asyncio.run(
        extractor.extract(
            [
                ChatMessage(
                    role="user",
                    content="Lập lịch trình đi Hà Nội 2 ngày, ngân sách 3 triệu, đi một mình",
                )
            ],
            None,
        )
    )
    assert result.intent == "plan_trip"
    assert result.destination_raw == "Hà Nội"
    assert result.duration_days == 2
    assert result.budget_vnd == 3_000_000
    assert result.party_type == "solo"
    assert result.party_size == 1


def test_extracts_budget_k_and_trieu() -> None:
    extractor = FakeTripContextExtractor()
    r1 = asyncio.run(extractor.extract([ChatMessage(role="user", content="đi chơi 500k")], None))
    r2 = asyncio.run(
        extractor.extract([ChatMessage(role="user", content="đi chơi 2.5 tr nhóm 4 người")], None)
    )
    assert r1.budget_vnd == 500_000
    assert r2.budget_vnd == 2_500_000
    assert r2.party_type == "group"
    assert r2.party_size == 4


def test_general_question_is_general() -> None:
    extractor = FakeTripContextExtractor()
    result = asyncio.run(
        extractor.extract([ChatMessage(role="user", content="Phở ở Hà Nội có gì ngon?")], None)
    )
    assert result.intent == "general"


def test_fixed_result_and_raise_error_overrides() -> None:
    fixed = ExtractionResult(intent="plan_trip", duration_days=4)
    extractor = FakeTripContextExtractor(fixed_result=fixed)
    assert asyncio.run(extractor.extract([ChatMessage(role="user", content="x")], None)) == fixed

    failing = FakeTripContextExtractor(raise_error=LLMTimeoutError())
    with pytest.raises(LLMTimeoutError):
        asyncio.run(failing.extract([ChatMessage(role="user", content="x")], None))
