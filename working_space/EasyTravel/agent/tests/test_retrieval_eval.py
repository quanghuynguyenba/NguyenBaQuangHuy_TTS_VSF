"""Tests for retrieval eval metrics and Hanoi dataset integrity."""

import json
from pathlib import Path

import pytest

from easytravel_agent.domain.retrieval_eval import (
    EvalCase,
    EvalCaseResult,
    hit_at_k,
    load_cases,
    reciprocal_rank,
    summarize,
)


def test_hit_and_mrr_metrics() -> None:
    assert hit_at_k(["a"], ["b", "a", "c"], 5) == 1.0
    assert hit_at_k(["a"], ["b", "c"], 5) == 0.0
    assert reciprocal_rank(["a"], ["b", "a", "c"], 5) == 0.5
    assert reciprocal_rank(["a"], ["b", "c"], 5) == 0.0


def test_summarize_separates_positive_and_negative() -> None:
    results = [
        EvalCaseResult(EvalCase("1", "q1", "exact", ("a",)), ("a", "b")),
        EvalCaseResult(EvalCase("2", "q2", "negative", ()), ()),
    ]
    summary = summarize(results)
    assert summary.hit_at_5 == 1.0
    assert summary.mrr_at_5 == 1.0
    assert summary.negative_rejection == 1.0
    assert summary.meets_thresholds()


def test_load_cases_rejects_unknown_type(tmp_path: Path) -> None:
    bad = tmp_path / "bad.jsonl"
    bad.write_text(
        '{"id":"1","query":"q","type":"weird","expectedPlaceSlugs":[]}\n', encoding="utf-8"
    )
    with pytest.raises(ValueError, match="invalid type"):
        load_cases(bad)


def test_hanoi_eval_dataset_counts_and_slugs_exist() -> None:
    repo_root = Path(__file__).resolve().parents[2]
    dataset_path = repo_root / "agent" / "evals" / "retrieval" / "hanoi_retrieval_v1.jsonl"
    places_path = repo_root / "data" / "kb" / "hanoi" / "places.json"

    cases = load_cases(dataset_path)
    assert len(cases) >= 40
    assert sum(1 for c in cases if c.type == "exact") >= 10
    assert sum(1 for c in cases if c.type == "paraphrase") >= 10
    assert sum(1 for c in cases if c.type == "attribute") >= 10
    assert sum(1 for c in cases if c.type == "negative") >= 6

    valid_slugs = {p["slug"] for p in json.loads(places_path.read_text(encoding="utf-8"))}
    for case in cases:
        for slug in case.expected_place_slugs:
            assert slug in valid_slugs, f"{case.id} references unknown slug {slug}"
