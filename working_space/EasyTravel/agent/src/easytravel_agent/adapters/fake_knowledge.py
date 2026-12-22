"""Fake and no-op Knowledge Base adapters for dev and tests."""

from collections.abc import Sequence

from easytravel_agent.domain.knowledge import KnowledgeSnippet
from easytravel_agent.ports.knowledge import KnowledgeError


class NoKnowledgeAdapter:
    async def search(self, query: str, top_k: int) -> list[KnowledgeSnippet]:
        _ = (query, top_k)
        return []


class FakeKnowledgeAdapter:
    def __init__(
        self,
        *,
        results: Sequence[KnowledgeSnippet] = (),
        raise_error: KnowledgeError | None = None,
    ) -> None:
        self._results = list(results)
        self._raise_error = raise_error
        self.queries: list[str] = []

    async def search(self, query: str, top_k: int) -> list[KnowledgeSnippet]:
        self.queries.append(query)
        if self._raise_error is not None:
            raise self._raise_error
        return self._results[:top_k]
