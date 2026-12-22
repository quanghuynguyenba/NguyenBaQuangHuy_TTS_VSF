"""Environment-backed settings for Easy Travel Agent."""

from functools import lru_cache
from typing import Literal, Self

from pydantic import Field, SecretStr, model_validator
from pydantic_settings import BaseSettings, SettingsConfigDict


class Settings(BaseSettings):
    model_config = SettingsConfigDict(
        env_prefix="AGENT_",
        env_file=("../.env", ".env"),
        extra="ignore",
    )

    env: Literal["development", "test", "production"] = "development"
    log_level: str = "INFO"

    llm_provider: Literal["fake", "gemini"] = "fake"
    gemini_api_key: SecretStr = SecretStr("")
    gemini_model: str = ""
    internal_token: SecretStr = SecretStr("")
    llm_timeout_seconds: float = Field(default=60.0, gt=0)
    extraction_timeout_seconds: float = Field(default=8.0, ge=1, le=15)

    kb_provider: Literal["none", "http"] = "none"
    product_api_base_url: str = "http://127.0.0.1:5080"
    kb_timeout_seconds: float = Field(default=3.0, ge=0.5, le=10.0)

    @model_validator(mode="after")
    def validate_gemini_config(self) -> Self:
        if self.llm_provider == "gemini":
            if not self.gemini_api_key.get_secret_value().strip():
                raise ValueError(
                    "Missing configuration 'AGENT_GEMINI_API_KEY' for Gemini provider."
                )
            if not self.gemini_model.strip():
                raise ValueError("Missing configuration 'AGENT_GEMINI_MODEL' for Gemini provider.")
        return self


@lru_cache
def get_settings() -> Settings:
    return Settings()
