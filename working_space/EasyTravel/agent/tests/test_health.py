"""Tests for the Agent health endpoint."""

from fastapi.testclient import TestClient

from easytravel_agent import __version__
from easytravel_agent.api.app import create_app
from easytravel_agent.config.settings import Settings


def test_health_returns_ok_and_version() -> None:
    app = create_app(settings=Settings(env="test", log_level="WARNING"))
    client = TestClient(app)

    response = client.get("/health")

    assert response.status_code == 200
    assert response.json() == {"status": "ok", "version": __version__}
