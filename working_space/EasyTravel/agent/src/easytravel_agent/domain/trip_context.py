"""Domain models and deterministic BR-01 rules for trip context slot filling."""

import unicodedata
from collections.abc import Sequence
from dataclasses import dataclass
from typing import Literal

Intent = Literal["plan_trip", "general"]
PartyType = Literal["solo", "group"]
TripContextStatus = Literal["collecting", "ready"]
SlotName = Literal["destination", "duration", "budget", "party"]

ALL_SLOTS: tuple[SlotName, ...] = ("destination", "duration", "budget", "party")
MAX_CLARIFICATION_ROUNDS = 2
EXTRACTION_HISTORY_LIMIT = 10
DEFAULT_BUDGET_PER_PERSON_PER_DAY_VND = 1_000_000

MIN_DURATION_DAYS = 1
MAX_DURATION_DAYS = 14
MIN_BUDGET_VND = 100_000
MAX_BUDGET_VND = 1_000_000_000
MIN_PARTY_SIZE = 1
MAX_PARTY_SIZE = 50

_HANOI_ALIASES = frozenset({"ha noi", "hanoi", "hn"})

_CLARIFICATION_PHRASES: dict[SlotName, str] = {
    "destination": "bạn muốn đi đâu",
    "duration": "đi mấy ngày",
    "budget": "ngân sách dự kiến khoảng bao nhiêu",
    "party": "bạn đi một mình hay đi nhóm (mấy người)",
}


@dataclass(frozen=True)
class TripContext:
    destination: str | None = None
    duration_days: int | None = None
    budget_vnd: int | None = None
    party_type: PartyType | None = None
    party_size: int | None = None
    clarification_rounds: int = 0
    status: TripContextStatus = "collecting"
    assumed_slots: tuple[SlotName, ...] = ()


@dataclass(frozen=True)
class ExtractionResult:
    intent: Intent
    destination_raw: str | None = None
    duration_days: int | None = None
    budget_vnd: int | None = None
    party_type: PartyType | None = None
    party_size: int | None = None


def _strip_accents(text: str) -> str:
    decomposed = unicodedata.normalize("NFD", text.replace("đ", "d").replace("Đ", "D"))
    stripped = "".join(ch for ch in decomposed if unicodedata.category(ch) != "Mn")
    return " ".join(stripped.lower().split())


def normalize_destination(raw: str | None) -> tuple[str | None, bool]:
    """Return (canonical_destination, is_unsupported_non_pilot_city)."""
    if raw is None or not raw.strip():
        return (None, False)
    normalized = _strip_accents(raw)
    if normalized in _HANOI_ALIASES:
        return ("Hà Nội", False)
    return (None, True)


def _has_any_extracted_slot(extracted: ExtractionResult) -> bool:
    return any(
        value is not None
        for value in (
            extracted.destination_raw,
            extracted.duration_days,
            extracted.budget_vnd,
            extracted.party_type,
            extracted.party_size,
        )
    )


def resolve_intent(extracted: ExtractionResult, previous: TripContext | None) -> Intent:
    if extracted.intent == "plan_trip":
        return "plan_trip"
    if (
        previous is not None
        and previous.status == "collecting"
        and (
            _has_any_extracted_slot(extracted)
            or previous.clarification_rounds >= MAX_CLARIFICATION_ROUNDS
        )
    ):
        return "plan_trip"
    return "general"


def merge_context(previous: TripContext | None, extracted: ExtractionResult) -> TripContext:
    base = previous if previous is not None else TripContext()
    assumed = set(base.assumed_slots)

    canonical_dest, _ = normalize_destination(extracted.destination_raw)
    destination = base.destination
    if canonical_dest is not None:
        destination = canonical_dest
        assumed.discard("destination")

    duration_days = base.duration_days
    if (
        extracted.duration_days is not None
        and MIN_DURATION_DAYS <= extracted.duration_days <= MAX_DURATION_DAYS
    ):
        duration_days = extracted.duration_days
        assumed.discard("duration")

    budget_vnd = base.budget_vnd
    if (
        extracted.budget_vnd is not None
        and MIN_BUDGET_VND <= extracted.budget_vnd <= MAX_BUDGET_VND
    ):
        budget_vnd = extracted.budget_vnd
        assumed.discard("budget")

    party_type = base.party_type
    party_size = base.party_size
    if extracted.party_type is not None:
        party_type = extracted.party_type
        assumed.discard("party")
        if party_type == "solo":
            party_size = 1
        elif extracted.party_size is not None and 2 <= extracted.party_size <= MAX_PARTY_SIZE:
            party_size = extracted.party_size
        elif base.party_type == "solo":
            party_size = None
    elif (
        extracted.party_size is not None
        and MIN_PARTY_SIZE <= extracted.party_size <= MAX_PARTY_SIZE
    ):
        if extracted.party_size == 1:
            party_type = "solo"
            party_size = 1
        else:
            party_type = "group"
            party_size = extracted.party_size
        assumed.discard("party")

    if party_type == "solo":
        party_size = 1

    ordered_assumed = tuple(slot for slot in ALL_SLOTS if slot in assumed)
    merged = TripContext(
        destination=destination,
        duration_days=duration_days,
        budget_vnd=budget_vnd,
        party_type=party_type,
        party_size=party_size,
        clarification_rounds=base.clarification_rounds,
        status=base.status,
        assumed_slots=ordered_assumed,
    )
    status: TripContextStatus = "ready" if not missing_slots(merged) else "collecting"
    return TripContext(
        destination=merged.destination,
        duration_days=merged.duration_days,
        budget_vnd=merged.budget_vnd,
        party_type=merged.party_type,
        party_size=merged.party_size,
        clarification_rounds=merged.clarification_rounds,
        status=status,
        assumed_slots=merged.assumed_slots,
    )


def missing_slots(ctx: TripContext) -> list[SlotName]:
    missing: list[SlotName] = []
    if ctx.destination is None:
        missing.append("destination")
    if ctx.duration_days is None:
        missing.append("duration")
    if ctx.budget_vnd is None:
        missing.append("budget")
    if ctx.party_type is None:
        missing.append("party")
    return missing


def apply_defaults(ctx: TripContext) -> TripContext:
    assumed = set(ctx.assumed_slots)

    destination = ctx.destination
    if destination is None:
        destination = "Hà Nội"
        assumed.add("destination")

    duration_days = ctx.duration_days
    if duration_days is None:
        duration_days = 1
        assumed.add("duration")

    party_type = ctx.party_type
    party_size = ctx.party_size
    if party_type is None:
        party_type = "solo"
        party_size = 1
        assumed.add("party")
    elif party_type == "solo":
        party_size = 1

    budget_vnd = ctx.budget_vnd
    if budget_vnd is None:
        multiplier = party_size if party_size is not None else (2 if party_type == "group" else 1)
        budget_vnd = DEFAULT_BUDGET_PER_PERSON_PER_DAY_VND * duration_days * multiplier
        assumed.add("budget")

    ordered_assumed = tuple(slot for slot in ALL_SLOTS if slot in assumed)
    return TripContext(
        destination=destination,
        duration_days=duration_days,
        budget_vnd=budget_vnd,
        party_type=party_type,
        party_size=party_size,
        clarification_rounds=ctx.clarification_rounds,
        status="ready",
        assumed_slots=ordered_assumed,
    )


def format_vnd(amount: int) -> str:
    return f"{amount:,}".replace(",", ".") + " ₫"


def _format_party(ctx: TripContext) -> str:
    if ctx.party_type == "solo":
        return "đi một mình"
    if ctx.party_size is not None:
        return f"nhóm {ctx.party_size} người"
    return "đi nhóm"


def _join_vietnamese(parts: Sequence[str]) -> str:
    if len(parts) == 1:
        return parts[0]
    if len(parts) == 2:
        return f"{parts[0]} và {parts[1]}"
    return ", ".join(parts[:-1]) + f" và {parts[-1]}"


def build_clarification_question(
    missing: Sequence[SlotName],
    *,
    round_number: int,
    unsupported_destination: bool,
) -> str:
    phrases = [_CLARIFICATION_PHRASES[slot] for slot in missing]
    prefix = "Hiện Easy Travel mới hỗ trợ lịch trình ở Hà Nội. " if unsupported_destination else ""
    question = (
        f"{prefix}Để gợi ý lịch trình sát nhu cầu, "
        f"bạn cho mình biết thêm {_join_vietnamese(phrases)}?"
    )
    if round_number >= 2:
        question += "\nNếu chưa chắc, bạn cứ bỏ qua — mình sẽ dùng mức phổ biến và ghi rõ giả định."
    return question


def build_context_preface(ctx: TripContext) -> str:
    dest = ctx.destination or "Hà Nội"
    days = ctx.duration_days or 1
    budget = format_vnd(ctx.budget_vnd or DEFAULT_BUDGET_PER_PERSON_PER_DAY_VND)
    party = _format_party(ctx)

    assumptions: list[str] = []
    if "destination" in ctx.assumed_slots:
        assumptions.append("điểm đến Hà Nội")
    if "duration" in ctx.assumed_slots:
        assumptions.append("đi 1 ngày")
    if "party" in ctx.assumed_slots:
        assumptions.append("đi một mình")
    if "budget" in ctx.assumed_slots:
        assumptions.append("ngân sách khoảng 1.000.000 ₫/người/ngày")
    assumptions.append("di chuyển bằng taxi/xe công nghệ kết hợp đi bộ")
    assumptions.append("ăn uống món địa phương mức giá tầm trung")

    return (
        f"Thông tin chuyến đi: {dest} · {days} ngày · khoảng {budget} · {party}.\n"
        f"Giả định: {'; '.join(assumptions)}.\n\n"
    )
