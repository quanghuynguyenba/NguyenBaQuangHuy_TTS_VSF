"""Port interface for intent classification and trip slot extraction."""

from collections.abc import Sequence
from typing import Protocol

from easytravel_agent.domain.chat import ChatMessage
from easytravel_agent.domain.trip_context import ExtractionResult, TripContext


class TripContextExtractorPort(Protocol):
    """Extracts intent and BR-01 trip slots from recent conversation messages."""

    async def extract(
        self,
        messages: Sequence[ChatMessage],
        previous: TripContext | None,
    ) -> ExtractionResult: ...
