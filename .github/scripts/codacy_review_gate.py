"""Publish Codacy review decisions using a dedicated GitHub App installation."""

import base64
from collections import defaultdict
from datetime import datetime, timezone
from http.client import HTTPException
import json
import logging
import os
import re
import subprocess
import time
from urllib.parse import quote, urlencode
from urllib.request import HTTPRedirectHandler, Request, build_opener


CHECK_NAME = "Codacy AI Review"
CODACY_BOT_ID = 61871480
PROTECTED_BASES = {"main", "feature/microsharp-capture-liveness"}
VERDICTS = {
    "No blocking issues noticed": (":white_check_mark:", "success"),
    "Worth a closer look": (":eyes:", "action_required"),
    "Resolve issues before merging": (":warning:", "failure"),
}
API_URL = "https://api.github.com"
LOGGER = logging.getLogger(__name__)
API_ERRORS = (OSError, HTTPException, ValueError, KeyError, TypeError, RuntimeError)


def review_result(head, reviews):
    matching = [
        review for review in reviews
        if review["user"] and review["user"]["id"] == CODACY_BOT_ID
        and review["user"]["type"] == "Bot" and review["commit_id"] == head
    ]
    if not matching:
        return None, "Waiting for Codacy AI Reviewer on this commit."

    current = max(matching, key=lambda review: (review["submitted_at"] or "", review["id"]))
    if current["state"] == "DISMISSED":
        return "action_required", "The current Codacy AI review was dismissed."
    if current["state"] == "CHANGES_REQUESTED":
        return "failure", "Codacy AI Reviewer requested changes."
    if current["state"] == "COMMENTED":
        lines = [line.strip() for line in (current["body"] or "").strip().splitlines() if line.strip()]
        if len(lines) >= 2 and lines[0] == "### Pull Request Overview":
            for verdict, (marker, conclusion) in VERDICTS.items():
                if lines[1] in {f"**{verdict}**", f"{marker} **{verdict}**"}:
                    return conclusion, f"Codacy AI Reviewer: {verdict}."
    return "action_required", "Codacy AI Reviewer did not supply a recognized current verdict."


class NoRedirect(HTTPRedirectHandler):
    def redirect_request(self, request, response, code, message, headers, new_url):
        return None


def request_json(path, token, method="GET", payload=None):
    data = json.dumps(payload).encode() if payload is not None else None
    headers = {
        "Accept": "application/vnd.github+json",
        "Authorization": f"Bearer {token}",
        "X-GitHub-Api-Version": "2022-11-28",
        "Content-Type": "application/json",
    }
    request = Request(API_URL + path, data=data, headers=headers, method=method)
    with build_opener(NoRedirect()).open(request, timeout=15) as response:
        return json.load(response)


def base64url(data):
    return base64.urlsafe_b64encode(data).rstrip(b"=")


def installation_token(app_id, installation_id, repository_id, private_key):
    now = int(time.time())
    header = base64url(b'{"alg":"RS256","typ":"JWT"}')
    claims = base64url(json.dumps({"iat": now - 60, "exp": now + 540, "iss": str(app_id)}).encode())
    message = header + b"." + claims
    signed = subprocess.run(
        ["openssl", "dgst", "-sha256", "-sign", private_key],
        input=message, capture_output=True, check=True, timeout=10,
    )
    jwt = (message + b"." + base64url(signed.stdout)).decode("ascii")
    result = request_json(
        f"/app/installations/{installation_id}/access_tokens", jwt, "POST",
        {"repository_ids": [repository_id],
         "permissions": {"checks": "write", "contents": "read", "pull_requests": "read"}},
    )
    return result["token"]


class GitHub:
    def __init__(self, repository, app_id, token):
        if app_id <= 0 or app_id in {15368, 56611}:
            raise ValueError("Configure a GitHub App dedicated to the review gate.")
        if not re.fullmatch(r"[a-zA-Z0-9_.-]+/[a-zA-Z0-9_.-]+", repository):
            raise ValueError("Expected the GitHub repository as owner/name.")
        self.app_id = app_id
        self.root = f"/repos/{repository}"
        self.token = token

    @classmethod
    def from_environment(cls):
        app_id = int(os.environ["REVIEW_GATE_APP_ID"])
        if app_id <= 0 or app_id in {15368, 56611}:
            raise ValueError("Configure a GitHub App dedicated to the review gate.")
        token = installation_token(
            app_id, int(os.environ["REVIEW_GATE_INSTALLATION_ID"]),
            int(os.environ["REVIEW_GATE_REPOSITORY_ID"]), os.environ["REVIEW_GATE_PRIVATE_KEY_FILE"],
        )
        return cls(os.environ["REVIEW_GATE_REPOSITORY"], app_id, token)

    def request(self, path, method="GET", payload=None):
        return request_json(self.root + path, self.token, method, payload)

    def paginate(self, path, *, items_key=None, **query):
        for page in range(1, 1001):
            params = urlencode(dict(query, per_page=100, page=page))
            response = self.request(f"{path}?{params}")
            items = response[items_key] if items_key else response
            yield from items
            if len(items) < 100:
                return
        raise RuntimeError(f"Pagination exceeded the limit for {path}")


def collect_candidate(api, listed, branches, groups, uncertain):
    head = listed["head"]["sha"]
    try:
        current = api.request(f"/pulls/{listed['number']}")
        base = current["base"]["ref"]
        head = current["head"]["sha"]
        if current["state"] != "open" or current["draft"] or base not in PROTECTED_BASES:
            return
        if current["mergeable"] is False:
            return
        merge_sha = current["merge_commit_sha"]
        if current["mergeable"] is not True or not merge_sha:
            uncertain.add(head)
        if not merge_sha:
            return
        if base not in branches:
            branches[base] = api.request(f"/branches/{quote(base, safe='')}")["commit"]["sha"]
        merge = api.request(f"/git/commits/{merge_sha}")
        if [parent["sha"] for parent in merge["parents"]] != [branches[base], head]:
            uncertain.add(head)
            return
        groups[merge_sha].append(current)
    except API_ERRORS as error:
        uncertain.add(head)
        LOGGER.warning("Could not verify pull request %s (%s).", listed["number"], type(error).__name__)


def pull_candidates(api):
    branches = {}
    groups = defaultdict(list)
    uncertain = set()

    try:
        for listed in api.paginate("/pulls", state="open"):
            if not listed["draft"] and listed["base"]["ref"] in PROTECTED_BASES:
                collect_candidate(api, listed, branches, groups, uncertain)
    except API_ERRORS as error:
        uncertain.add(None)
        LOGGER.warning("Could not enumerate every open pull request (%s).", type(error).__name__)

    return groups, uncertain


def check_decision(api, pulls):
    decisions = []
    summary = []
    for pull in sorted(pulls, key=lambda pull: pull["number"]):
        reviews = list(api.paginate(f"/pulls/{pull['number']}/reviews"))
        outcome, detail = review_result(pull["head"]["sha"], reviews)
        decisions.append(outcome)
        summary.append(f"PR #{pull['number']}: {detail}")

    for blocked in ("failure", "action_required", None):
        if blocked in decisions:
            return blocked, "\n\n".join(summary)
    return "success", "\n\n".join(summary)


def current_check(api, merge_sha):
    runs = api.paginate(
        f"/commits/{merge_sha}/check-runs", items_key="check_runs",
        check_name=CHECK_NAME, app_id=api.app_id, filter="all",
    )
    return max((
        run for run in runs
        if run["name"] == CHECK_NAME and run["head_sha"] == merge_sha
        and (run.get("app") or {}).get("id") == api.app_id
    ), key=lambda run: run["id"], default=None)


def publish_check(api, merge_sha, result, summary):
    current = current_check(api, merge_sha)
    if current and current["status"] == "completed" and result is None:
        # Revoke an earlier conclusion without depending on selection between duplicate runs.
        result = "action_required"
    status = "completed" if result else "in_progress"
    if current and (current["status"], current["conclusion"], current["output"]["summary"]) == (
        status, result, summary
    ):
        return
    update = {"status": status, "output": {"title": CHECK_NAME, "summary": summary}}
    if result:
        update.update(conclusion=result, completed_at=datetime.now(timezone.utc).isoformat())
    if current:
        api.request(f"/check-runs/{current['id']}", "PATCH", update)
    else:
        api.request("/check-runs", "POST", dict(update, head_sha=merge_sha, name=CHECK_NAME))


def reconcile(api):
    groups, uncertain = pull_candidates(api)
    retry = bool(uncertain)
    for merge_sha, pulls in groups.items():
        try:
            result, summary = check_decision(api, pulls)
        except API_ERRORS as error:
            result, summary = "action_required", "Could not verify all current Codacy reviews."
            retry = True
            LOGGER.warning("Could not verify reviews for %s (%s).", merge_sha, type(error).__name__)
        if result == "success" and (None in uncertain or pulls[0]["head"]["sha"] in uncertain):
            result, summary = None, "Waiting to verify all pull requests for this test merge commit."
        try:
            publish_check(api, merge_sha, result, summary)
        except API_ERRORS as error:
            retry = True
            LOGGER.warning("Could not publish the review check for %s (%s).", merge_sha, type(error).__name__)
    return retry
