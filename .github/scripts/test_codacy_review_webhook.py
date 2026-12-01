import hashlib
import hmac
import io
import json
import unittest
from unittest.mock import Mock

from codacy_review_gate import reconcile
from codacy_review_webhook import MAX_PAYLOAD, make_application
from test_codacy_review_gate import HEAD, MERGE, check_run, fake_api, pull, review


SECRET = b"test-secret"
REPOSITORY = 523


def delivery(event, *, payload=None, secret=SECRET):
    body = json.dumps(payload if payload is not None else {"repository": {"id": REPOSITORY}}).encode()
    return {
        "REQUEST_METHOD": "POST", "CONTENT_LENGTH": str(len(body)), "wsgi.input": io.BytesIO(body),
        "HTTP_X_GITHUB_EVENT": event,
        "HTTP_X_HUB_SIGNATURE_256": "sha256=" + hmac.new(secret, body, hashlib.sha256).hexdigest(),
    }


class WebhookTests(unittest.TestCase):
    def setUp(self):
        self.wake = Mock()
        self.start = Mock()
        self.app = make_application(SECRET, REPOSITORY, self.wake)

    def assert_response(self, request, status):
        self.assertEqual(self.app(request, self.start), [b""])
        self.assertEqual(self.start.call_args.args[0], status)

    def test_all_review_changes_wake_the_reconciler(self):
        for action in ("submitted", "edited", "dismissed"):
            with self.subTest(action=action):
                self.wake.reset_mock()
                event = delivery("pull_request_review", payload={
                    "repository": {"id": REPOSITORY}, "action": action,
                    "review": {"body": "The worker must fetch the current review from GitHub."},
                })
                self.assert_response(event, "202 Accepted")
                self.wake.assert_called_once_with()

    def test_base_push_and_pull_state_changes_wake_the_reconciler(self):
        for event, detail in (
            ("push", {"ref": "refs/heads/main"}),
            ("pull_request", {"action": "synchronize"}),
            ("pull_request", {"action": "ready_for_review"}),
        ):
            with self.subTest(event=event, detail=detail):
                self.wake.reset_mock()
                self.assert_response(
                    delivery(event, payload={"repository": {"id": REPOSITORY}, **detail}), "202 Accepted",
                )
                self.wake.assert_called_once_with()

    def test_wrong_signature_or_repository_does_not_trigger_processing(self):
        for event in (
            delivery("pull_request_review", secret=b"wrong"),
            delivery("pull_request_review", payload={"repository": {"id": 999}, "action": "submitted"}),
        ):
            self.assert_response(event, "403 Forbidden")
        self.wake.assert_not_called()

    def test_unsupported_method_and_oversized_delivery_are_rejected(self):
        self.assert_response({"REQUEST_METHOD": "GET"}, "405 Method Not Allowed")
        self.assert_response({"REQUEST_METHOD": "POST", "CONTENT_LENGTH": str(MAX_PAYLOAD + 1)},
                             "413 Content Too Large")
        self.wake.assert_not_called()

    def test_ping_and_unrelated_authenticated_events_leave_the_worker_idle(self):
        self.assert_response(delivery("ping", payload={}), "200 OK")
        self.assert_response(delivery("installation"), "202 Accepted")
        self.assert_response(delivery("push", payload={
            "repository": {"id": REPOSITORY}, "ref": "refs/heads/another-branch",
        }), "202 Accepted")
        self.wake.assert_not_called()

    def test_signed_review_replay_reconciles_using_current_github_state(self):
        api = fake_api()
        reviews = [review(HEAD)]
        runs = [check_run("completed", "success")]
        routes = {
            "/pulls/8": pull(8),
            "/branches/main": {"commit": {"sha": "base-tip"}},
            f"/git/commits/{MERGE}": {"parents": [{"sha": "base-tip"}, {"sha": HEAD}]},
        }

        def request(path, method="GET", payload=None):
            if method == "PATCH":
                self.assertEqual(path, "/check-runs/42")
                runs[0] = check_run(payload["status"], payload["conclusion"], payload["output"]["summary"])
                return runs[0]
            return routes[path]

        api.request.side_effect = request
        api.paginate.side_effect = lambda path, **kwargs: {
            "/pulls": [pull(8)],
            "/pulls/8/reviews": reviews,
            f"/commits/{MERGE}/check-runs": runs,
        }[path]
        app = make_application(SECRET, REPOSITORY, lambda: reconcile(api))

        reviews[0] = review(HEAD, state="DISMISSED")
        for action in ("dismissed", "submitted", "edited"):
            app(delivery("pull_request_review", payload={
                "repository": {"id": REPOSITORY}, "action": action, "review": review(HEAD),
            }), self.start)
            self.assertEqual(self.start.call_args.args[0], "202 Accepted")
            self.assertEqual(runs[0]["conclusion"], "action_required")

        writes = [item for item in api.request.call_args_list if len(item.args) > 1]
        self.assertEqual(len(writes), 1)
