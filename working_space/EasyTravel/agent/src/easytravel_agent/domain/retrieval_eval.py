"""Pure metric helpers for Knowledge Base retrieval evaluation."""

import json
from collections.abc import Sequence
from dataclasses import dataclass
from pathlib import Path
from typing import Literal

EvalCaseType = Literal["exact", "paraphrase", "attribute", "negative"]
_VALID_TYPES: frozenset[str] = frozenset({"exact", "paraphrase", "attribute", "negative"})


@dataclass(frozen=True)
class EvalCase:
    id: str
    query: str
    type: EvalCaseType
    expected_place_slugs: tuple[str, ...]


@dataclass(frozen=True)
class EvalCaseResult:
    case: EvalCase
    returned_slugs: tuple[str, ...]


@dataclass(frozen=True)
class EvalSummary:
    total_cases: int
    positive_cases: int
    negative_cases: int
    hit_at_5: float
    mrr_at_5: float
    negative_rejection: float

    def meets_thresholds(self) -> bool:
        return self.hit_at_5 >= 0.85 and self.mrr_at_5 >= 0.70 and self.negative_rejection >= 0.80


def hit_at_k(expected: Sequence[str], ranked: Sequence[str], k: int = 5) -> float:
    expected_set = set(expected)
    if not expected_set:
        return 0.0
    return 1.0 if any(slug in expected_set for slug in ranked[:k]) else 0.0


def reciprocal_rank(expected: Sequence[str], ranked: Sequence[str], k: int = 5) -> float:
    expected_set = set(expected)
    if not expected_set:
        return 0.0
    for idx, slug in enumerate(ranked[:k], start=1):
        if slug in expected_set:
            return 1.0 / idx
    return 0.0


def summarize(results: Sequence[EvalCaseResult]) -> EvalSummary:
    positive = [r for r in results if r.case.type != "negative"]
    negative = [r for r in results if r.case.type == "negative"]

    hit_sum = sum(hit_at_k(r.case.expected_place_slugs, r.returned_slugs, 5) for r in positive)
    mrr_sum = sum(
        reciprocal_rank(r.case.expected_place_slugs, r.returned_slugs, 5) for r in positive
    )
    rejected = sum(1 for r in negative if len(r.returned_slugs) == 0)

    return EvalSummary(
        total_cases=len(results),
        positive_cases=len(positive),
        negative_cases=len(negative),
        hit_at_5=hit_sum / len(positive) if positive else 0.0,
        mrr_at_5=mrr_sum / len(positive) if positive else 0.0,
        negative_rejection=rejected / len(negative) if negative else 0.0,
    )


def load_cases(path: Path) -> list[EvalCase]:
    cases: list[EvalCase] = []
    for line_no, raw_line in enumerate(path.read_text(encoding="utf-8").splitlines(), start=1):
        line = raw_line.strip()
        if not line:
            continue
        item = json.loads(line)
        case_type = item.get("type")
        if case_type not in _VALID_TYPES:
            raise ValueError(f"{path}:{line_no}: invalid type {case_type!r}")
        expected = tuple(str(s) for s in item.get("expectedPlaceSlugs", []))
        cases.append(
            EvalCase(
                id=str(item["id"]),
                query=str(item["query"]),
                type=case_type,
                expected_place_slugs=expected,
            )
        )
    return cases
