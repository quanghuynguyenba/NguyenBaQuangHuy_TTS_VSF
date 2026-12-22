"""Composition root selecting concrete adapters from Settings."""

from easytravel_agent.adapters.fake_knowledge import NoKnowledgeAdapter
from easytravel_agent.adapters.fake_llm import FakeLLMAdapter
from easytravel_agent.adapters.fake_trip_context import FakeTripContextExtractor
from easytravel_agent.adapters.gemini_llm import GeminiLLMAdapter
from easytravel_agent.adapters.gemini_trip_context import GeminiTripContextExtractor
from easytravel_agent.adapters.http_knowledge import HttpKnowledgeAdapter
from easytravel_agent.config.settings import Settings
from easytravel_agent.ports.knowledge import KnowledgePort
from easytravel_agent.ports.llm import LLMPort
from easytravel_agent.ports.trip_context import TripContextExtractorPort


def build_knowledge(settings: Settings) -> KnowledgePort:
    """Instantiate the configured KnowledgePort adapter."""
    if settings.kb_provider == "http":
        return HttpKnowledgeAdapter(
            base_url=settings.product_api_base_url,
            internal_token=settings.internal_token.get_secret_value(),
            timeout_seconds=settings.kb_timeout_seconds,
        )
    return NoKnowledgeAdapter()


def build_llm(settings: Settings) -> LLMPort:
    """Instantiate the configured LLMPort adapter."""
    if settings.llm_provider == "gemini":
        return GeminiLLMAdapter(
            api_key=settings.gemini_api_key.get_secret_value(),
            model=settings.gemini_model,
        )
    return FakeLLMAdapter()


def build_trip_context_extractor(settings: Settings) -> TripContextExtractorPort:
    """Instantiate the configured TripContextExtractorPort adapter."""
    if settings.llm_provider == "gemini":
        return GeminiTripContextExtractor(
            api_key=settings.gemini_api_key.get_secret_value(),
            model=settings.gemini_model,
        )
    return FakeTripContextExtractor()
