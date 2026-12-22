"""Run Hanoi KB retrieval evaluation against .NET POST /internal/kb/search."""

import os
import sys
from datetime import date
from pathlib import Path

import httpx

from easytravel_agent.domain.retrieval_eval import EvalCaseResult, load_cases, summarize


def main() -> int:
    base_url = os.environ.get("AGENT_PRODUCT_API_BASE_URL", "http://127.0.0.1:5080").rstrip("/")
    token = os.environ.get("AGENT_INTERNAL_TOKEN", "")
    provider = os.environ.get("KB__Embedding__Provider", "gemini")  # noqa: SIM112
    model = os.environ.get("KB__Embedding__Model", "gemini-embedding-001")  # noqa: SIM112
    min_score = os.environ.get("KB__Search__MinScore", "0.63")  # noqa: SIM112
    dataset_path = Path(__file__).with_name("hanoi_retrieval_v1.jsonl")
    cases = load_cases(dataset_path)

    results: list[EvalCaseResult] = []
    with httpx.Client(base_url=base_url, timeout=10.0) as client:
        for case in cases:
            resp = client.post(
                "/internal/kb/search",
                json={"query": case.query, "topK": 5},
                headers={"X-Internal-Token": token},
            )
            resp.raise_for_status()
            slugs = tuple(str(item["placeSlug"]) for item in resp.json().get("results", []))
            results.append(EvalCaseResult(case=case, returned_slugs=slugs))

    summary = summarize(results)
    today = date.today().isoformat()
    report_dir = Path(__file__).with_name("reports")
    report_dir.mkdir(parents=True, exist_ok=True)
    report_path = report_dir / f"{today}.md"

    failed_lines = [
        f"  - `{r.case.id}` ({r.case.type}): expected={list(r.case.expected_place_slugs)} "
        f"got={list(r.returned_slugs)}"
        for r in results
        if (
            (r.case.type == "negative" and len(r.returned_slugs) > 0)
            or (
                r.case.type != "negative"
                and not set(r.case.expected_place_slugs).intersection(r.returned_slugs[:5])
            )
        )
    ]

    lines = [
        f"# Hanoi KB Retrieval Eval — {today}",
        "",
        f"- Provider: `{provider}`",
        f"- Embedding model: `{model}`",
        f"- MinScore: `{min_score}`",
        f"- Total cases: {summary.total_cases} ({summary.positive_cases} positive, "
        f"{summary.negative_cases} negative)",
        f"- Hit@5: {summary.hit_at_5:.3f} (target >= 0.850)",
        f"- MRR@5: {summary.mrr_at_5:.3f} (target >= 0.700)",
        f"- Negative rejection: {summary.negative_rejection:.3f} (target >= 0.800)",
        f"- Verdict: {'PASS' if summary.meets_thresholds() else 'FAIL'}",
        f"- Failed cases: {len(failed_lines)}",
        *failed_lines,
    ]
    report_path.write_text("\n".join(lines) + "\n", encoding="utf-8")
    print("\n".join(lines))
    return 0 if summary.meets_thresholds() else 1


if __name__ == "__main__":
    sys.exit(main())
