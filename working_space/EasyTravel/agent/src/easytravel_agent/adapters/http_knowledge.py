"""HTTP adapter calling .NET POST /internal/kb/search."""

from datetime import date
from typing import Literal

import httpx

from easytravel_agent.domain.knowledge import KB_SNIPPET_MAX_CHARS, KnowledgeSnippet
from easytravel_agent.ports.knowledge import KnowledgeError


class HttpKnowledgeAdapter:
    def __init__(
        self,
        *,
        base_url: str,
        internal_token: str,
        timeout_seconds: float = 3.0,
        transport: httpx.AsyncBaseTransport | None = None,
    ) -> None:
        self._client = httpx.AsyncClient(
            base_url=base_url.rstrip("/"),
            timeout=timeout_seconds,
            transport=transport,
        )
        self._internal_token = internal_token

    async def aclose(self) -> None:
        await self._client.aclose()

    async def search(self, query: str, top_k: int) -> list[KnowledgeSnippet]:
        try:
            response = await self._client.post(
                "/internal/kb/search",
                json={"query": query, "topK": top_k},
                headers={"X-Internal-Token": self._internal_token},
            )
        except httpx.TimeoutException as exc:
            raise KnowledgeError("timeout") from exc
        except httpx.HTTPError as exc:
            raise KnowledgeError(type(exc).__name__) from exc

        if response.status_code != 200:
            raise KnowledgeError(f"http_{response.status_code}")

        try:
            payload = response.json()
            raw_results = payload.get("results")
            if not isinstance(raw_results, list):
                raise ValueError("results must be a list")

            snippets: list[KnowledgeSnippet] = []
            for item in raw_results:
                raw_date = item.get("verifiedAt")
                verified_at = date.fromisoformat(raw_date) if isinstance(raw_date, str) else None
                content = str(item["content"])[:KB_SNIPPET_MAX_CHARS]
                source_type: Literal["place", "narration"] = (
                    "narration" if item.get("sourceType") == "narration" else "place"
                )
                snippets.append(
                    KnowledgeSnippet(
                        place_name=str(item["placeName"]),
                        source_type=source_type,
                        title=str(item["title"]) if item.get("title") is not None else None,
                        content=content,
                        verified=item.get("verificationStatus") == "verified",
                        verified_at=verified_at,
                        source_urls=tuple(str(u) for u in item.get("sourceUrls", [])),
                        score=float(item.get("score", 0.0)),
                    )
                )
            return snippets
        except (ValueError, KeyError, TypeError) as exc:
            raise KnowledgeError("invalid_json") from exc
