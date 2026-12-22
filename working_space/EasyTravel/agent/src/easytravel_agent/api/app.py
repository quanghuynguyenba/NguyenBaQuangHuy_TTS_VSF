"""FastAPI application factory for Easy Travel Agent."""

import logging
from collections.abc import Awaitable, Callable

from fastapi import FastAPI, Request
from fastapi.exception_handlers import request_validation_exception_handler
from fastapi.exceptions import RequestValidationError
from fastapi.responses import JSONResponse, Response

from easytravel_agent import __version__
from easytravel_agent.api.chat import is_valid_internal_token
from easytravel_agent.api.chat import router as chat_router
from easytravel_agent.api.schemas import HealthResponse
from easytravel_agent.config.container import (
    build_knowledge,
    build_llm,
    build_trip_context_extractor,
)
from easytravel_agent.config.settings import Settings, get_settings
from easytravel_agent.ports.knowledge import KnowledgePort
from easytravel_agent.ports.llm import LLMPort
from easytravel_agent.ports.trip_context import TripContextExtractorPort

_CHAT_STREAM_PATH = "/v1/chat/stream"


def create_app(
    settings: Settings | None = None,
    llm: LLMPort | None = None,
    trip_context_extractor: TripContextExtractorPort | None = None,
    knowledge: KnowledgePort | None = None,
) -> FastAPI:
    resolved_settings = settings or get_settings()
    resolved_llm = llm if llm is not None else build_llm(resolved_settings)
    resolved_extractor = (
        trip_context_extractor
        if trip_context_extractor is not None
        else build_trip_context_extractor(resolved_settings)
    )
    resolved_knowledge = knowledge if knowledge is not None else build_knowledge(resolved_settings)
    logging.basicConfig(level=resolved_settings.log_level.upper())

    app = FastAPI(title="Easy Travel Agent", version=__version__)
    app.state.settings = resolved_settings
    app.state.llm = resolved_llm
    app.state.trip_context_extractor = resolved_extractor
    app.state.knowledge = resolved_knowledge

    @app.middleware("http")
    async def check_internal_token_before_validation(
        request: Request,
        call_next: Callable[[Request], Awaitable[Response]],
    ) -> Response:
        if request.url.path == _CHAT_STREAM_PATH:
            provided = request.headers.get("x-internal-token")
            if not is_valid_internal_token(provided, resolved_settings):
                return JSONResponse(status_code=401, content={"detail": "Unauthorized"})
        return await call_next(request)

    @app.exception_handler(RequestValidationError)
    async def validation_exception_handler(
        request: Request,
        exc: RequestValidationError,
    ) -> Response:
        if request.url.path == _CHAT_STREAM_PATH:
            return JSONResponse(
                status_code=422,
                content={
                    "code": "INVALID_REQUEST",
                    "message": "Yêu cầu tới trợ lý AI không hợp lệ.",
                    "retryable": False,
                },
            )
        return await request_validation_exception_handler(request, exc)

    @app.get("/health", response_model=HealthResponse, tags=["Health"])
    async def health() -> HealthResponse:
        return HealthResponse(status="ok", version=__version__)

    app.include_router(chat_router)

    return app
