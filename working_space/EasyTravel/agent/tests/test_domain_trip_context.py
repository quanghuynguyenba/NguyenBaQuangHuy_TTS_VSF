"""Unit tests for domain trip_context BR-01 rules."""

from easytravel_agent.domain.trip_context import (
    ExtractionResult,
    TripContext,
    apply_defaults,
    build_clarification_question,
    build_context_preface,
    format_vnd,
    merge_context,
    missing_slots,
    normalize_destination,
    resolve_intent,
)


def test_normalize_destination_accepts_hanoi_variants() -> None:
    for raw in ("Hà Nội", "Ha Noi", "hà nội", "Hanoi", "HN", "  hn  "):
        assert normalize_destination(raw) == ("Hà Nội", False)


def test_normalize_destination_flags_other_city() -> None:
    assert normalize_destination("Đà Lạt") == (None, True)
    assert normalize_destination(None) == (None, False)
    assert normalize_destination("   ") == (None, False)


def test_merge_overrides_non_null_and_keeps_previous() -> None:
    prev = TripContext(destination="Hà Nội", duration_days=2, budget_vnd=2_000_000)
    merged = merge_context(
        prev,
        ExtractionResult(intent="plan_trip", duration_days=3, party_type="group", party_size=4),
    )
    assert merged.destination == "Hà Nội"
    assert merged.duration_days == 3
    assert merged.budget_vnd == 2_000_000
    assert merged.party_type == "group"
    assert merged.party_size == 4
    assert merged.status == "ready"


def test_merge_solo_forces_party_size_one() -> None:
    merged = merge_context(
        None,
        ExtractionResult(intent="plan_trip", party_type="solo", party_size=5),
    )
    assert merged.party_type == "solo"
    assert merged.party_size == 1


def test_merge_drops_out_of_range_values() -> None:
    merged = merge_context(
        None,
        ExtractionResult(
            intent="plan_trip",
            duration_days=0,
            budget_vnd=50_000,
            party_type="group",
            party_size=99,
        ),
    )
    assert merged.duration_days is None
    assert merged.budget_vnd is None
    assert merged.party_size is None


def test_merge_removes_user_provided_slot_from_assumed() -> None:
    prev = TripContext(
        destination="Hà Nội",
        duration_days=1,
        budget_vnd=1_000_000,
        party_type="solo",
        party_size=1,
        status="ready",
        assumed_slots=("duration", "budget"),
    )
    merged = merge_context(prev, ExtractionResult(intent="plan_trip", budget_vnd=5_000_000))
    assert merged.budget_vnd == 5_000_000
    assert merged.assumed_slots == ("duration",)


def test_resolve_intent_sticky_while_collecting() -> None:
    collecting = TripContext(destination="Hà Nội", clarification_rounds=1, status="collecting")
    assert (
        resolve_intent(ExtractionResult(intent="general", duration_days=2), collecting)
        == "plan_trip"
    )
    assert resolve_intent(ExtractionResult(intent="general"), collecting) == "general"


def test_resolve_intent_plan_trip_after_two_rounds_even_without_slots() -> None:
    collecting = TripContext(destination="Hà Nội", clarification_rounds=2, status="collecting")
    assert resolve_intent(ExtractionResult(intent="general"), collecting) == "plan_trip"


def test_missing_slots_order() -> None:
    assert missing_slots(TripContext()) == ["destination", "duration", "budget", "party"]


def test_apply_defaults_fills_budget_after_duration_and_party() -> None:
    ctx = TripContext(duration_days=3, party_type="group", party_size=4)
    ready = apply_defaults(ctx)
    assert ready.destination == "Hà Nội"
    assert ready.duration_days == 3
    assert ready.budget_vnd == 12_000_000
    assert ready.status == "ready"
    assert ready.assumed_slots == ("destination", "budget")


def test_clarification_question_round_1_lists_all_missing() -> None:
    q = build_clarification_question(
        ["budget", "party"],
        round_number=1,
        unsupported_destination=False,
    )
    assert q == (
        "Để gợi ý lịch trình sát nhu cầu, bạn cho mình biết thêm "
        "ngân sách dự kiến khoảng bao nhiêu "
        "và bạn đi một mình hay đi nhóm (mấy người)?"
    )


def test_clarification_question_round_2_adds_skip_hint() -> None:
    q = build_clarification_question(
        ["duration"],
        round_number=2,
        unsupported_destination=False,
    )
    assert "Nếu chưa chắc, bạn cứ bỏ qua — mình sẽ dùng mức phổ biến và ghi rõ giả định." in q


def test_clarification_question_unsupported_destination_prefix() -> None:
    q = build_clarification_question(
        ["destination"],
        round_number=1,
        unsupported_destination=True,
    )
    assert q.startswith("Hiện Easy Travel mới hỗ trợ lịch trình ở Hà Nội. ")


def test_context_preface_with_assumptions() -> None:
    ctx = TripContext(
        destination="Hà Nội",
        duration_days=2,
        budget_vnd=3_000_000,
        party_type="solo",
        party_size=1,
        status="ready",
        assumed_slots=("budget",),
    )
    preface = build_context_preface(ctx)
    assert "Thông tin chuyến đi: Hà Nội · 2 ngày · khoảng 3.000.000 ₫ · đi một mình." in preface
    assert "ngân sách khoảng 1.000.000 ₫/người/ngày" in preface
    assert "di chuyển bằng taxi/xe công nghệ kết hợp đi bộ" in preface


def test_format_vnd_uses_dot_separator() -> None:
    assert format_vnd(3_000_000) == "3.000.000 ₫"
