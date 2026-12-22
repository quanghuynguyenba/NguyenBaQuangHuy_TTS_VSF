# Hanoi KB Retrieval Evaluation

Evaluate `POST /internal/kb/search` against `hanoi_retrieval_v1.jsonl` (42 cases).

```powershell
$env:AGENT_PRODUCT_API_BASE_URL = "http://127.0.0.1:5080"
$env:AGENT_INTERNAL_TOKEN = "<your-internal-token>"
.\.venv\Scripts\python evals/retrieval/run_retrieval_eval.py
```

Acceptance thresholds:
- Hit@5 >= 0.85
- MRR@5 >= 0.70
- Negative rejection >= 0.80
