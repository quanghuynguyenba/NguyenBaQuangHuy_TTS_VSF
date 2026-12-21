"""Gemini structured-output extractor for intent and BR-01 trip slots."""

import json
import logging
from collections.abc import Sequence
from dataclasses import asdict
from typing import Any, Literal

from google import genai
from google.genai import errors as genai_errors
from google.genai import types
from pydantic import BaseModel, ValidationError

from easytravel_agent.domain.chat import (
    ChatDomainError,
    ChatMessage,
    LLMTimeoutError,
    LLMUnavailableError,
)
from easytravel_agent.domain.prompts import TRIP_CONTEXT_EXTRACTION_PROMPT_V1
from easytravel_agent.domain.trip_context import (
    EXTRACTION_HISTORY_LIMIT,
    ExtractionResult,
    TripContext,
)

logger = logging.getLogger(__name__)


class _ExtractionSchema(BaseModel):
    intent: Literal["plan_trip", "general"]
    destination_raw: str | None = None
    duration_days: int | None = None
    budget_vnd: int | None = None
    party_type: Literal["solo", "group"] | None = None
    party_size: int | None = None


def _to_gemini_role(role: str) -> str:
    return "model" if role == "assistant" else "user"


class GeminiTripContextExtractor:
    """Uses Gemini JSON structured output (temperature=0) to extract trip slots."""

    def __init__(
        self,
        *,
        api_key: str,
        model: str,
        client: Any | None = None,
    ) -> None:
        self._model = model
        self._client = client if client is not None else genai.Client(api_key=api_key)

    async def extract(
        self,
        messages: Sequence[ChatMessage],
        previous: TripContext | None,
    ) -> ExtractionResult:
        recent = list(messages[-EXTRACTION_HISTORY_LIMIT:])
        contents = [
            types.Content(
                role=_to_gemini_role(msg.role),
                parts=[types.Part.from_text(text=msg.content)],
            )
            for msg in recent
        ]
        if previous is not None:
            prev_json = json.dumps(asdict(previous), ensure_ascii=False)
            contents.append(
                types.Content(
                    role="user",
                    parts=[
                        types.Part.from_text(
                            text=f"Ngữ cảnh chuyến đi trước đó (JSON): {prev_json}"
                        )
                    ],
                )
            )

        config = types.GenerateContentConfig(
            system_instruction=TRIP_CONTEXT_EXTRACTION_PROMPT_V1,
            response_mime_type="application/json",
            response_schema=_ExtractionSchema,
            temperature=0.0,
        )

        try:
            response = await self._client.aio.models.generate_content(
                model=self._model,
                contents=contents,
                config=config,
            )
            raw_text = getattr(response, "text", None)
            if not raw_text:
                raise ChatDomainError(
                    "INTERNAL",
                    "Empty structured output from extractor.",
                    retryable=False,
                )
            parsed = _ExtractionSchema.model_validate_json(raw_text)
        except TimeoutError as exc:
            logger.warning("Gemini trip context extraction failed with %s.", type(exc).__name__)
            raise LLMTimeoutError() from exc
        except genai_errors.APIError as exc:
            code = getattr(exc, "code", None)
            logger.warning(
                "Gemini trip context extraction failed with %s (status=%s).",
                type(exc).__name__,
                code,
            )
            if code in (408, 504):
                raise LLMTimeoutError() from exc
            raise LLMUnavailableError() from exc
        except (ValidationError, ValueError) as exc:
            logger.warning("Gemini trip context extraction invalid JSON: %s.", type(exc).__name__)
            raise ChatDomainError(
                "INTERNAL",
                "Invalid JSON structured output from extractor.",
                retryable=False,
            ) from exc
        except ChatDomainError:
            raise
        except Exception as exc:
            logger.warning("Gemini trip context extraction failed with %s.", type(exc).__name__)
            raise ChatDomainError(
                "INTERNAL",
                "Trip context extraction failed.",
                retryable=False,
            ) from exc

        return ExtractionResult(
            intent=parsed.intent,
            destination_raw=parsed.destination_raw,
            duration_days=parsed.duration_days,
            budget_vnd=parsed.budget_vnd,
            party_type=parsed.party_type,
            party_size=parsed.party_size,
        )
