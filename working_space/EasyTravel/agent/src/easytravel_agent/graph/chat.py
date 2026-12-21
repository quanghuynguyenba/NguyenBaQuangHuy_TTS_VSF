"""Minimal async chat workflow runner (pre-LangGraph pass-through)."""

import asyncio
import logging
from collections.abc import AsyncIterator, Sequence

from easytravel_agent.domain.chat import (
    ChatDomainError,
    ChatMessage,
    DeltaEvent,
    DoneEvent,
    ErrorEvent,
    StreamEvent,
)
from easytravel_agent.ports.llm import LLMPort

logger = logging.getLogger(__name__)


async def run_chat(
    llm: LLMPort,
    messages: Sequence[ChatMessage],
    *,
    timeout_seconds: float,
    system_prompt: str | None = None,
) -> AsyncIterator[StreamEvent]:
    """Stream LLM text chunks as StreamEvents, enforcing timeout and error mapping."""
    try:
        async with asyncio.timeout(timeout_seconds):
            async for chunk in llm.stream(messages, system_prompt=system_prompt):
                if chunk:
                    yield DeltaEvent(text=chunk)
        yield DoneEvent(finish_reason="stop")
    except TimeoutError:
        yield ErrorEvent(
            code="LLM_TIMEOUT",
            message="Yêu cầu tới trợ lý AI quá thời gian.",
            retryable=True,
        )
    except ChatDomainError as exc:
        yield ErrorEvent(code=exc.code, message=exc.message, retryable=exc.retryable)
    except Exception as exc:
        logger.warning("run_chat failed with %s.", type(exc).__name__)
        yield ErrorEvent(
            code="INTERNAL",
            message="Đã xảy ra lỗi nội bộ khi xử lý yêu cầu.",
            retryable=False,
        )
