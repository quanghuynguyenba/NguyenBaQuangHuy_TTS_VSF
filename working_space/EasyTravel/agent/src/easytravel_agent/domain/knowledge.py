"""Domain models for Knowledge Base retrieval snippets."""

from dataclasses import dataclass
from datetime import date
from typing import Literal

KB_QUERY_MAX_CHARS = 500
KB_TOP_K = 5
KB_SNIPPET_MAX_CHARS = 1200


@dataclass(frozen=True)
class KnowledgeSnippet:
    place_name: str
    source_type: Literal["place", "narration"]
    title: str | None
    content: str
    verified: bool
    verified_at: date | None
    source_urls: tuple[str, ...]
    score: float

    def truncated_content(self) -> str:
        if len(self.content) <= KB_SNIPPET_MAX_CHARS:
            return self.content
        return self.content[:KB_SNIPPET_MAX_CHARS].rstrip() + "…"
