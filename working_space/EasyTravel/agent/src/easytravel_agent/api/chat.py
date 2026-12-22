"""SSE chat streaming endpoint (contract v1.1 with optional tripContext)."""

import hmac
import json
import logging
import time
from collections.abc import AsyncIterator
from typing import Literal
from uuid import UUID

from fastapi import APIRouter, Depends, Header, HTTPException, Request, status
from fastapi.responses import StreamingResponse
from pydantic import BaseModel, ConfigDict, Field, field_validator, model_validator

from easytravel_agent.config.settings import Settings
from easytravel_agent.domain.chat import (
    MAX_CONTENT_LENGTH,
    MAX_MESSAGES,
    ChatMessage,
    ContextEvent,
    DeltaEvent,
    DoneEvent,
    ErrorEvent,
    StreamEvent,
)
from easytravel_agent.domain.trip_context import (
    MAX_BUDGET_VND,
    MAX_CLARIFICATION_ROUNDS,
    MAX_DURATION_DAYS,
    MAX_PARTY_SIZE,
    MIN_BUDGET_VND,
    MIN_DURATION_DAYS,
    SlotName,
    TripContext,
)
from easytravel_agent.graph.trip_turn import run_trip_turn
from easytravel_agent.ports.llm import LLMPort
from easytravel_agent.ports.trip_context import TripContextExtractorPort

logger = logging.getLogger(__name__)

router = APIRouter(prefix="/v1", tags=["Chat"])

_VALID_ASSUMED_SLOTS = frozenset({"destination", "duration", "budget", "party"})


class ChatMessageSchema(BaseModel):
    model_config = ConfigDict(extra="forbid")

    role: Literal["user", "assistant"]
    content: str = Field(min_length=1, max_length=MAX_CONTENT_LENGTH)

    @field_validator("content")
    @classmethod
    def content_must_not_be_blank(cls, value: str) -> str:
        if not value.strip():
            raise ValueError("content must not be blank")
        return value


class TripContextSchema(BaseModel):
    model_config = ConfigDict(extra="forbid", populate_by_name=True)

    destination: str | None = Field(default=None, max_length=100)
    duration_days: int | None = Field(
        default=None,
        alias="durationDays",
        ge=MIN_DURATION_DAYS,
        le=MAX_DURATION_DAYS,
    )
    budget_vnd: int | None = Field(
        default=None,
        alias="budgetVnd",
        ge=MIN_BUDGET_VND,
        le=MAX_BUDGET_VND,
    )
    party_type: Literal["solo", "group"] | None = Field(default=None, alias="partyType")
    party_size: int | None = Field(default=None, alias="partySize", ge=1, le=MAX_PARTY_SIZE)
    clarification_rounds: int = Field(
        default=0,
        alias="clarificationRounds",
        ge=0,
        le=MAX_CLARIFICATION_ROUNDS,
    )
    status: Literal["collecting", "ready"] = "collecting"
    assumed_slots: list[SlotName] = Field(default_factory=list, alias="assumedSlots")

    @field_validator("destination")
    @classmethod
    def destination_must_be_pilot(cls, value: str | None) -> str | None:
        if value is not None and value != "Hà Nội":
            raise ValueError("only Hà Nội destination is supported")
        return value

    @field_validator("assumed_slots")
    @classmethod
    def assumed_slots_must_be_unique_valid(cls, value: list[SlotName]) -> list[SlotName]:
        if len(value) != len(set(value)) or any(s not in _VALID_ASSUMED_SLOTS for s in value):
            raise ValueError("invalid assumedSlots")
        return value

    @model_validator(mode="after")
    def validate_invariants(self) -> "TripContextSchema":
        if self.party_type == "solo" and self.party_size != 1:
            raise ValueError("solo partyType requires partySize == 1")
        if self.party_type == "group" and self.party_size is not None and self.party_size < 2:
            raise ValueError("group partyType requires partySize >= 2 or null")
        if self.party_type is None and self.party_size is not None:
            raise ValueError("partySize requires partyType")

        has_all_slots = all(
            value is not None
            for value in (
                self.destination,
                self.duration_days,
                self.budget_vnd,
                self.party_type,
            )
        )
        if self.status == "ready" and not has_all_slots:
            raise ValueError("ready status requires all four slots")
        if self.status == "collecting" and has_all_slots:
            raise ValueError("collecting status cannot have all four slots")
        return self

    def to_domain(self) -> TripContext:
        return TripContext(
            destination=self.destination,
            duration_days=self.duration_days,
            budget_vnd=self.budget_vnd,
            party_type=self.party_type,
            party_size=self.party_size,
            clarification_rounds=self.clarification_rounds,
            status=self.status,
            assumed_slots=tuple(self.assumed_slots),
        )


class ChatStreamRequest(BaseModel):
    model_config = ConfigDict(extra="forbid", populate_by_name=True)

    conversation_id: UUID = Field(alias="conversationId")
    locale: str = Field(default="vi-VN", min_length=1)
    messages: list[ChatMessageSchema] = Field(min_length=1, max_length=MAX_MESSAGES)
    trip_context: TripContextSchema | None = Field(default=None, alias="tripContext")

    @model_validator(mode="after")
    def last_message_must_be_user(self) -> "ChatStreamRequest":
        if self.messages[-1].role != "user":
            raise ValueError("last message role must be 'user'")
        return self


def _get_settings(request: Request) -> Settings:
    settings: Settings = request.app.state.settings
    return settings


def _get_llm(request: Request) -> LLMPort:
    llm: LLMPort = request.app.state.llm
    return llm


def _get_extractor(request: Request) -> TripContextExtractorPort:
    extractor: TripContextExtractorPort = request.app.state.trip_context_extractor
    return extractor


def is_valid_internal_token(provided_token: str | None, settings: Settings) -> bool:
    expected = settings.internal_token.get_secret_value()
    if not expected or not provided_token:
        return False
    return hmac.compare_digest(provided_token.encode("utf-8"), expected.encode("utf-8"))


def verify_internal_token(
    x_internal_token: str | None = Header(default=None, alias="X-Internal-Token"),
    settings: Settings = Depends(_get_settings),  # noqa: B008
) -> None:
    if not is_valid_internal_token(x_internal_token, settings):
        raise HTTPException(
            status_code=status.HTTP_401_UNAUTHORIZED,
            detail="Unauthorized",
        )


def _format_context_payload(event: ContextEvent) -> dict[str, object]:
    ctx = event.trip_context
    return {
        "intent": event.intent,
        "tripContext": {
            "destination": ctx.destination,
            "durationDays": ctx.duration_days,
            "budgetVnd": ctx.budget_vnd,
            "partyType": ctx.party_type,
            "partySize": ctx.party_size,
            "clarificationRounds": ctx.clarification_rounds,
            "status": ctx.status,
            "assumedSlots": list(ctx.assumed_slots),
        },
        "missingSlots": list(event.missing_slots),
    }


def _format_sse(event: StreamEvent) -> str:
    if isinstance(event, ContextEvent):
        payload = json.dumps(
            _format_context_payload(event),
            ensure_ascii=False,
            separators=(",", ":"),
        )
        return f"event: context\ndata: {payload}\n\n"
    if isinstance(event, DeltaEvent):
        payload = json.dumps({"text": event.text}, ensure_ascii=False, separators=(",", ":"))
        return f"event: delta\ndata: {payload}\n\n"
    if isinstance(event, DoneEvent):
        payload = json.dumps(
            {"finishReason": event.finish_reason},
            ensure_ascii=False,
            separators=(",", ":"),
        )
        return f"event: done\ndata: {payload}\n\n"
    if isinstance(event, ErrorEvent):
        payload = json.dumps(
            {
                "code": event.code,
                "message": event.message,
                "retryable": event.retryable,
            },
            ensure_ascii=False,
            separators=(",", ":"),
        )
        return f"event: error\ndata: {payload}\n\n"
    raise AssertionError(f"Unexpected stream event type: {type(event).__name__}")


@router.post("/chat/stream", dependencies=[Depends(verify_internal_token)])
async def chat_stream(
    body: ChatStreamRequest,
    request: Request,
    x_request_id: str | None = Header(default=None, alias="X-Request-Id"),
    settings: Settings = Depends(_get_settings),  # noqa: B008
    llm: LLMPort = Depends(_get_llm),  # noqa: B008
    extractor: TripContextExtractorPort = Depends(_get_extractor),  # noqa: B008
) -> StreamingResponse:
    domain_messages = [ChatMessage(role=m.role, content=m.content) for m in body.messages]
    previous_ctx = body.trip_context.to_domain() if body.trip_context is not None else None
    total_chars = sum(len(m.content) for m in domain_messages)
    started = time.perf_counter()

    async def event_generator() -> AsyncIterator[str]:
        terminal = "disconnected"
        intent_log = "-"
        context_status_log = "-"
        missing_count_log = 0
        rounds_log = 0
        try:
            async for event in run_trip_turn(
                llm,
                extractor,
                domain_messages,
                previous_ctx,
                llm_timeout_seconds=settings.llm_timeout_seconds,
                extraction_timeout_seconds=settings.extraction_timeout_seconds,
                knowledge=getattr(request.app.state, "knowledge", None),
                kb_timeout_seconds=settings.kb_timeout_seconds,
            ):
                if await request.is_disconnected():
                    break
                if isinstance(event, ContextEvent):
                    intent_log = event.intent
                    context_status_log = event.trip_context.status
                    missing_count_log = len(event.missing_slots)
                    rounds_log = event.trip_context.clarification_rounds
                elif isinstance(event, DoneEvent):
                    terminal = "done"
                elif isinstance(event, ErrorEvent):
                    terminal = event.code
                yield _format_sse(event)
        finally:
            elapsed_ms = int((time.perf_counter() - started) * 1000)
            logger.info(
                "chat_stream finished conversation_id=%s request_id=%s "
                "message_count=%d total_chars=%d intent=%s context_status=%s "
                "missing_count=%d clarification_rounds=%d outcome=%s duration_ms=%d",
                body.conversation_id,
                x_request_id or "-",
                len(domain_messages),
                total_chars,
                intent_log,
                context_status_log,
                missing_count_log,
                rounds_log,
                terminal,
                elapsed_ms,
            )

    return StreamingResponse(
        event_generator(),
        media_type="text/event-stream",
        headers={"Cache-Control": "no-cache", "X-Accel-Buffering": "no"},
    )
