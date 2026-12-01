"""Receive authenticated GitHub App events and reconcile from a trusted checkout."""

import hashlib
import hmac
import json
import logging
import os
from pathlib import Path
import threading

from codacy_review_gate import GitHub, PROTECTED_BASES, reconcile


LOGGER = logging.getLogger(__name__)
MAX_PAYLOAD = 2 * 1024 * 1024
REVIEW_ACTIONS = {"submitted", "edited", "dismissed"}
PULL_ACTIONS = {
    "opened", "edited", "reopened", "synchronize", "ready_for_review", "converted_to_draft", "closed",
}


def is_reconcile_event(event, payload):
    if event == "pull_request_review":
        return payload.get("action") in REVIEW_ACTIONS
    if event == "pull_request":
        return payload.get("action") in PULL_ACTIONS
    return event == "push" and payload.get("ref") in {f"refs/heads/{base}" for base in PROTECTED_BASES}


def read_delivery(environ, secret, repository_id):
    if environ.get("REQUEST_METHOD") != "POST":
        return "405 Method Not Allowed", False

    try:
        size = int(environ.get("CONTENT_LENGTH") or "0")
    except ValueError:
        return "400 Bad Request", False
    if size < 1:
        return "400 Bad Request", False
    if size > MAX_PAYLOAD:
        return "413 Content Too Large", False

    body = environ["wsgi.input"].read(size)
    signature = environ.get("HTTP_X_HUB_SIGNATURE_256", "").encode()
    expected = b"sha256=" + hmac.new(secret, body, hashlib.sha256).hexdigest().encode()
    if not hmac.compare_digest(signature, expected):
        return "403 Forbidden", False

    try:
        payload = json.loads(body)
    except (UnicodeError, ValueError):
        return "400 Bad Request", False
    if not isinstance(payload, dict):
        return "400 Bad Request", False
    event = environ.get("HTTP_X_GITHUB_EVENT")
    if event == "ping":
        return "200 OK", False
    repository = payload.get("repository")
    if not isinstance(repository, dict) or repository.get("id") != repository_id:
        return "403 Forbidden", False
    return "202 Accepted", is_reconcile_event(event, payload)


def make_application(secret, repository_id, wake_worker):
    def application(environ, start_response):
        status, reconcile_event = read_delivery(environ, secret, repository_id)
        if reconcile_event:
            wake_worker()
        start_response(status, [("Content-Length", "0")])
        return [b""]

    return application


def reconciliation_worker(wake):
    interval = 0
    while True:
        wake.wait(interval)
        wake.clear()
        try:
            retry = reconcile(GitHub.from_environment())
            interval = 30 if retry else 300
        except Exception as error:
            LOGGER.error("GitHub review reconciliation failed (%s).", type(error).__name__)
            interval = 30


def create_application():
    secret = Path(os.environ["REVIEW_GATE_WEBHOOK_SECRET_FILE"]).read_bytes().strip()
    if not secret:
        raise ValueError("The GitHub App webhook secret is empty.")
    repository_id = int(os.environ["REVIEW_GATE_REPOSITORY_ID"])
    wake = threading.Event()
    threading.Thread(target=reconciliation_worker, args=(wake,), daemon=True).start()
    return make_application(secret, repository_id, wake.set)
