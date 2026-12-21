"""Deterministic rule-based trip context extractor for dev and tests."""

import re
from collections.abc import Sequence

from easytravel_agent.domain.chat import ChatDomainError, ChatMessage
from easytravel_agent.domain.trip_context import (
    ExtractionResult,
    Intent,
    PartyType,
    TripContext,
)

_HANOI_RE = re.compile(r"\b(hà nội|ha noi|hanoi|hn)\b", re.IGNORECASE)
_OTHER_CITY_RE = re.compile(r"\b(đà lạt|sài gòn|đà nẵng|huế|hội an)\b", re.IGNORECASE)
_DURATION_RE = re.compile(r"(\d+)\s*ngày", re.IGNORECASE)
_BUDGET_TRIEU_RE = re.compile(r"(\d+(?:[.,]\d+)?)\s*(triệu|tr|củ)\b", re.IGNORECASE)
_BUDGET_K_RE = re.compile(r"(\d+)\s*k\b", re.IGNORECASE)
_SOLO_RE = re.compile(r"\b(một mình|solo)\b", re.IGNORECASE)
_GROUP_SIZE_RE = re.compile(r"(\d+)\s*người", re.IGNORECASE)
_GROUP_RE = re.compile(r"\b(nhóm|bạn bè|gia đình)\b", re.IGNORECASE)
_PLAN_INTENT_RE = re.compile(
    r"\b(lịch trình|kế hoạch|đi chơi|du lịch|chuyến đi)\b",
    re.IGNORECASE,
)
_GENERAL_FOOD_RE = re.compile(r"\bcó gì ngon\b", re.IGNORECASE)


class FakeTripContextExtractor:
    """Rule-based extractor with optional fixed result or injected error for tests."""

    def __init__(
        self,
        *,
        fixed_result: ExtractionResult | None = None,
        raise_error: ChatDomainError | None = None,
    ) -> None:
        self._fixed_result = fixed_result
        self._raise_error = raise_error

    async def extract(
        self,
        messages: Sequence[ChatMessage],
        previous: TripContext | None,
    ) -> ExtractionResult:
        _ = previous
        if self._raise_error is not None:
            raise self._raise_error
        if self._fixed_result is not None:
            return self._fixed_result

        last_user = next((m.content for m in reversed(messages) if m.role == "user"), "")
        if not last_user:
            return ExtractionResult(intent="general")

        destination_raw: str | None = None
        if (m := _HANOI_RE.search(last_user)) or (m := _OTHER_CITY_RE.search(last_user)):
            destination_raw = m.group(1)

        duration_days: int | None = None
        if m := _DURATION_RE.search(last_user):
            duration_days = int(m.group(1))

        budget_vnd: int | None = None
        if m := _BUDGET_TRIEU_RE.search(last_user):
            raw_num = float(m.group(1).replace(",", "."))
            budget_vnd = round(raw_num * 1_000_000)
        elif m := _BUDGET_K_RE.search(last_user):
            budget_vnd = int(m.group(1)) * 1_000

        party_type: PartyType | None = None
        party_size: int | None = None
        if _SOLO_RE.search(last_user):
            party_type = "solo"
            party_size = 1
        elif m := _GROUP_SIZE_RE.search(last_user):
            count = int(m.group(1))
            if count == 1:
                party_type = "solo"
                party_size = 1
            else:
                party_type = "group"
                party_size = count
        elif _GROUP_RE.search(last_user):
            party_type = "group"

        extracted_slot_count = sum(
            value is not None for value in (destination_raw, duration_days, budget_vnd, party_type)
        )
        is_plan = (
            bool(_PLAN_INTENT_RE.search(last_user)) or extracted_slot_count >= 2
        ) and not bool(_GENERAL_FOOD_RE.search(last_user))
        intent: Intent = "plan_trip" if is_plan else "general"

        return ExtractionResult(
            intent=intent,
            destination_raw=destination_raw,
            duration_days=duration_days,
            budget_vnd=budget_vnd,
            party_type=party_type,
            party_size=party_size,
        )
