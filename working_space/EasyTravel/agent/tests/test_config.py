"""Unit tests for Settings validation and build_llm composition."""

import pytest
from pydantic import SecretStr, ValidationError

from easytravel_agent.adapters.fake_llm import FakeLLMAdapter
from easytravel_agent.adapters.gemini_llm import GeminiLLMAdapter
from easytravel_agent.config.container import build_llm
from easytravel_agent.config.settings import Settings


def test_gemini_provider_requires_api_key() -> None:
    with pytest.raises(ValidationError, match="AGENT_GEMINI_API_KEY"):
        Settings(
            _env_file=None,  # type: ignore[call-arg]
            llm_provider="gemini",
            gemini_api_key=SecretStr(""),
            gemini_model="gemini-test",
        )


def test_gemini_provider_requires_model() -> None:
    with pytest.raises(ValidationError, match="AGENT_GEMINI_MODEL"):
        Settings(
            _env_file=None,  # type: ignore[call-arg]
            llm_provider="gemini",
            gemini_api_key=SecretStr("fake-key"),
            gemini_model="",
        )


def test_build_llm_returns_fake_by_default() -> None:
    settings = Settings(_env_file=None)  # type: ignore[call-arg]
    assert isinstance(build_llm(settings), FakeLLMAdapter)


def test_build_llm_returns_gemini_when_configured() -> None:
    settings = Settings(
        _env_file=None,  # type: ignore[call-arg]
        llm_provider="gemini",
        gemini_api_key=SecretStr("fake-key"),
        gemini_model="gemini-test",
    )
    assert isinstance(build_llm(settings), GeminiLLMAdapter)


def test_extraction_timeout_setting_bounds() -> None:
    with pytest.raises(ValidationError):
        Settings(_env_file=None, extraction_timeout_seconds=0)  # type: ignore[call-arg]
    with pytest.raises(ValidationError):
        Settings(_env_file=None, extraction_timeout_seconds=16)  # type: ignore[call-arg]
