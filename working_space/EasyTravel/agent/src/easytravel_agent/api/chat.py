"""SSE chat streaming endpoint (contract v1)."""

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
    DeltaEvent,
    DoneEvent,
    ErrorEvent,
    StreamEvent,
)
from easytravel_agent.graph.chat import run_chat
from easytravel_agent.ports.llm import LLMPort

logger = logging.getLogger(__name__)

router = APIRouter(prefix="/v1", tags=["Chat"])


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


class ChatStreamRequest(BaseModel):
    model_config = ConfigDict(extra="forbid", populate_by_name=True)

    conversation_id: UUID = Field(alias="conversationId")
    locale: str = Field(default="vi-VN", min_length=1)
    messages: list[ChatMessageSchema] = Field(min_length=1, max_length=MAX_MESSAGES)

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


def _format_sse(event: StreamEvent) -> str:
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
) -> StreamingResponse:
    domain_messages = [ChatMessage(role=m.role, content=m.content) for m in body.messages]
    total_chars = sum(len(m.content) for m in domain_messages)
    started = time.perf_counter()

    async def event_generator() -> AsyncIterator[str]:
        terminal = "disconnected"
        try:
            async for event in run_chat(
                llm,
                domain_messages,
                timeout_seconds=settings.llm_timeout_seconds,
            ):
                if await request.is_disconnected():
                    break
                if isinstance(event, DoneEvent):
                    terminal = "done"
                elif isinstance(event, ErrorEvent):
                    terminal = event.code
                yield _format_sse(event)
        finally:
            elapsed_ms = int((time.perf_counter() - started) * 1000)
            logger.info(
                "chat_stream finished conversation_id=%s request_id=%s "
                "message_count=%d total_chars=%d outcome=%s duration_ms=%d",
                body.conversation_id,
                x_request_id or "-",
                len(domain_messages),
                total_chars,
                terminal,
                elapsed_ms,
            )

    return StreamingResponse(
        event_generator(),
        media_type="text/event-stream",
        headers={"Cache-Control": "no-cache", "X-Accel-Buffering": "no"},
    )
