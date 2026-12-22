"""Port interface for Knowledge Base retrieval."""

from typing import Protocol

from easytravel_agent.domain.knowledge import KnowledgeSnippet


class KnowledgeError(Exception):
    """Raised when KB retrieval fails or returns invalid data."""

    def __init__(self, error_type: str) -> None:
        super().__init__(error_type)
        self.error_type = error_type


class KnowledgePort(Protocol):
    async def search(self, query: str, top_k: int) -> list[KnowledgeSnippet]: ...
