"""Google Gemini LLM adapter powered by the google-genai SDK."""

import logging
from collections.abc import AsyncIterator, Sequence
from typing import Any

from google import genai
from google.genai import errors as genai_errors
from google.genai import types

from easytravel_agent.domain.chat import (
    ChatDomainError,
    ChatMessage,
    LLMTimeoutError,
    LLMUnavailableError,
)

logger = logging.getLogger(__name__)


def _to_gemini_role(role: str) -> str:
    return "model" if role == "assistant" else "user"


class GeminiLLMAdapter:
    """Streams completions from Gemini using client.aio.models.generate_content_stream."""

    def __init__(
        self,
        *,
        api_key: str,
        model: str,
        client: Any | None = None,
    ) -> None:
        self._model = model
        self._client = client if client is not None else genai.Client(api_key=api_key)

    async def stream(
        self,
        messages: Sequence[ChatMessage],
        system_prompt: str | None = None,
    ) -> AsyncIterator[str]:
        contents = [
            types.Content(
                role=_to_gemini_role(msg.role),
                parts=[types.Part.from_text(text=msg.content)],
            )
            for msg in messages
        ]
        config = (
            types.GenerateContentConfig(system_instruction=system_prompt) if system_prompt else None
        )

        try:
            response_stream = await self._client.aio.models.generate_content_stream(
                model=self._model,
                contents=contents,
                config=config,
            )
            async for chunk in response_stream:
                text = getattr(chunk, "text", None)
                if text:
                    yield str(text)
        except TimeoutError as exc:
            logger.warning("Gemini stream failed with %s.", type(exc).__name__)
            raise LLMTimeoutError() from exc
        except genai_errors.APIError as exc:
            code = getattr(exc, "code", None)
            logger.warning("Gemini stream failed with %s (status=%s).", type(exc).__name__, code)
            if code in (408, 504):
                raise LLMTimeoutError() from exc
            raise LLMUnavailableError() from exc
        except Exception as exc:
            logger.warning("Gemini stream failed with %s.", type(exc).__name__)
            raise ChatDomainError(
                "INTERNAL",
                "Không thể xử lý yêu cầu lúc này.",
                retryable=False,
            ) from exc
