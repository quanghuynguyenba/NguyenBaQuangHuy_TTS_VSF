"""Composition root selecting concrete adapters from Settings."""

from easytravel_agent.adapters.fake_llm import FakeLLMAdapter
from easytravel_agent.adapters.gemini_llm import GeminiLLMAdapter
from easytravel_agent.config.settings import Settings
from easytravel_agent.ports.llm import LLMPort


def build_llm(settings: Settings) -> LLMPort:
    """Instantiate the configured LLMPort adapter."""
    if settings.llm_provider == "gemini":
        return GeminiLLMAdapter(
            api_key=settings.gemini_api_key.get_secret_value(),
            model=settings.gemini_model,
        )
    return FakeLLMAdapter()
