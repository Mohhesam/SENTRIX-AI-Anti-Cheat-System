import sys
from pathlib import Path

import pytest
from fastapi.testclient import TestClient

ROOT = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(ROOT))

import api_server  # noqa: E402

SAMPLE = ROOT.parent / "sample-data" / "telemetry.csv"


@pytest.fixture
def client(monkeypatch):
    monkeypatch.setattr(api_server, "API_KEY", "")
    return TestClient(api_server.app)


def send(client, content, name="telemetry.csv", **kwargs):
    return client.post("/predict-csv", files={"file": (name, content, "text/csv")}, **kwargs)


def test_model_is_loaded(client):
    body = client.get("/health").json()
    assert body["status"] == "ok"
    assert body["model_name"] == "XGBoost"


def test_sample_session_is_clean(client):
    body = send(client, SAMPLE.read_bytes()).json()
    assert body["status"] == "ok"
    assert body["window_count"] == 125
    assert body["session_label"] == "Clean"


def test_short_session_has_no_verdict(client):
    first_rows = b"\n".join(SAMPLE.read_bytes().splitlines()[:6])
    body = send(client, first_rows).json()
    assert body["status"] == "not_enough_valid_gameplay"
    assert body["is_cheating"] is None


def test_other_files_are_refused(client):
    assert send(client, b"hello", name="notes.txt").status_code == 400


def test_api_key_is_checked(client, monkeypatch):
    monkeypatch.setattr(api_server, "API_KEY", "secret")
    assert send(client, SAMPLE.read_bytes()).status_code == 401
    assert send(client, SAMPLE.read_bytes(), headers={"X-API-Key": "secret"}).status_code == 200
