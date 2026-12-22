"""Turn orchestrator for intent detection, BR-01 slot filling, and chat streaming."""

import asyncio
import logging
from collections.abc import AsyncIterator, Sequence

from easytravel_agent.domain.chat import (
    ChatMessage,
    ContextEvent,
    DeltaEvent,
    DoneEvent,
    StreamEvent,
)
from easytravel_agent.domain.knowledge import KB_QUERY_MAX_CHARS, KB_TOP_K, KnowledgeSnippet
from easytravel_agent.domain.prompts import build_chat_system_prompt
from easytravel_agent.domain.trip_context import (
    MAX_CLARIFICATION_ROUNDS,
    TripContext,
    apply_defaults,
    build_clarification_question,
    build_context_preface,
    merge_context,
    missing_slots,
    normalize_destination,
    resolve_intent,
)
from easytravel_agent.graph.chat import run_chat
from easytravel_agent.ports.knowledge import KnowledgeError, KnowledgePort
from easytravel_agent.ports.llm import LLMPort
from easytravel_agent.ports.trip_context import TripContextExtractorPort

logger = logging.getLogger(__name__)


async def _retrieve_knowledge(
    knowledge: KnowledgePort | None,
    messages: Sequence[ChatMessage],
    timeout_seconds: float,
) -> list[KnowledgeSnippet]:
    if knowledge is None:
        return []
    last_user = next((m.content for m in reversed(messages) if m.role == "user"), "")
    query = last_user.strip()[:KB_QUERY_MAX_CHARS]
    if not query:
        return []
    try:
        async with asyncio.timeout(timeout_seconds):
            results = await knowledge.search(query, KB_TOP_K)
        logger.info(
            "kb_outcome=%s kb_hits=%d",
            "hit" if results else "empty",
            len(results),
        )
        return results
    except (KnowledgeError, TimeoutError) as exc:
        logger.warning("kb_outcome=error error_type=%s", type(exc).__name__)
        return []


async def run_trip_turn(
    llm: LLMPort,
    extractor: TripContextExtractorPort,
    messages: Sequence[ChatMessage],
    previous: TripContext | None,
    *,
    llm_timeout_seconds: float,
    extraction_timeout_seconds: float,
    knowledge: KnowledgePort | None = None,
    kb_timeout_seconds: float = 3.0,
) -> AsyncIterator[StreamEvent]:
    """Extract intent/slots, enforce BR-01 max 2 clarification rounds, then stream reply."""
    try:
        async with asyncio.timeout(extraction_timeout_seconds):
            extracted = await extractor.extract(messages, previous)
    except Exception as exc:
        logger.warning("trip_context extraction failed error_type=%s", type(exc).__name__)
        snippets = await _retrieve_knowledge(knowledge, messages, kb_timeout_seconds)
        if previous is not None:
            yield ContextEvent(
                intent="general",
                trip_context=previous,
                missing_slots=tuple(missing_slots(previous)),
            )
        async for evt in run_chat(
            llm,
            messages,
            timeout_seconds=llm_timeout_seconds,
            system_prompt=build_chat_system_prompt(previous, snippets),
        ):
            yield evt
        return

    intent = resolve_intent(extracted, previous)
    if intent == "general":
        snippets = await _retrieve_knowledge(knowledge, messages, kb_timeout_seconds)
        if previous is not None:
            yield ContextEvent(
                intent="general",
                trip_context=previous,
                missing_slots=tuple(missing_slots(previous)),
            )
        async for evt in run_chat(
            llm,
            messages,
            timeout_seconds=llm_timeout_seconds,
            system_prompt=build_chat_system_prompt(previous, snippets),
        ):
            yield evt
        return

    _, unsupported_destination = normalize_destination(extracted.destination_raw)
    merged = merge_context(previous, extracted)
    missing = missing_slots(merged)

    if missing and merged.clarification_rounds < MAX_CLARIFICATION_ROUNDS:
        next_round = merged.clarification_rounds + 1
        collecting = TripContext(
            destination=merged.destination,
            duration_days=merged.duration_days,
            budget_vnd=merged.budget_vnd,
            party_type=merged.party_type,
            party_size=merged.party_size,
            clarification_rounds=next_round,
            status="collecting",
            assumed_slots=merged.assumed_slots,
        )
        question = build_clarification_question(
            missing,
            round_number=next_round,
            unsupported_destination=unsupported_destination,
        )
        yield ContextEvent(
            intent="plan_trip",
            trip_context=collecting,
            missing_slots=tuple(missing),
        )
        yield DeltaEvent(text=question)
        yield DoneEvent(finish_reason="stop")
        return

    ready = (
        apply_defaults(merged)
        if missing
        else TripContext(
            destination=merged.destination,
            duration_days=merged.duration_days,
            budget_vnd=merged.budget_vnd,
            party_type=merged.party_type,
            party_size=merged.party_size,
            clarification_rounds=merged.clarification_rounds,
            status="ready",
            assumed_slots=merged.assumed_slots,
        )
    )
    yield ContextEvent(
        intent="plan_trip",
        trip_context=ready,
        missing_slots=(),
    )
    yield DeltaEvent(text=build_context_preface(ready))
    async for evt in run_chat(
        llm,
        messages,
        timeout_seconds=llm_timeout_seconds,
        system_prompt=build_chat_system_prompt(ready),
    ):
        yield evt
