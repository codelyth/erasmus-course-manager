
from fastapi.testclient import TestClient

from app.config import settings
from app.main import app


client = TestClient(app)


def test_health_returns_success():
    response = client.get("/health")

    assert response.status_code == 200
    assert response.json()["status"] == "ok"


def test_health_returns_service_metadata():
    data = client.get("/health").json()

    assert data["service"] == settings.service_name
    assert data["version"] == settings.version


def test_face_auth_is_not_ready():
    data = client.get("/health").json()

    assert data["face_auth_ready"] is False
