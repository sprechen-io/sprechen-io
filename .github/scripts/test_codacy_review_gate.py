from http.client import IncompleteRead
import os
import unittest
from unittest.mock import Mock, call, patch

from codacy_review_gate import (
    CHECK_NAME, CODACY_BOT_ID, GitHub, check_decision, installation_token, publish_check,
    pull_candidates, reconcile, review_result,
)


APP = 901
MERGE = "candidate-merge"
HEAD = "candidate-head"


def review(head, verdict="No blocking issues noticed", *, identity=CODACY_BOT_ID,
           timestamp="2026-01-01T00:00:00Z", review_id=1, state="COMMENTED"):
    marker = {
        "No blocking issues noticed": ":white_check_mark:",
        "Worth a closer look": ":eyes:",
        "Resolve issues before merging": ":warning:",
    }.get(verdict, ":warning:")
    return {
        "id": review_id, "user": {"id": identity, "type": "Bot"}, "commit_id": head,
        "submitted_at": timestamp, "state": state,
        "body": f"### Pull Request Overview\n\n{marker} **{verdict}**",
    }


def pull(number, *, base="main", head=HEAD, draft=False, state="open", mergeable=True, merge=MERGE):
    return {
        "number": number, "base": {"ref": base}, "head": {"sha": head},
        "draft": draft, "state": state, "mergeable": mergeable, "merge_commit_sha": merge,
    }


def check_run(status, conclusion, summary="Previous outcome.", *, app=APP, check_id=42):
    return {
        "id": check_id, "name": CHECK_NAME, "head_sha": MERGE, "app": {"id": app},
        "status": status, "conclusion": conclusion, "output": {"summary": summary},
    }


def fake_api():
    api = Mock()
    api.app_id = APP
    return api


class ReviewResultTests(unittest.TestCase):
    def test_missing_stale_or_wrong_bot_is_pending(self):
        wrong_type = review(HEAD)
        wrong_type["user"]["type"] = "User"
        reviews = [review("previous"), review(HEAD, identity=123), wrong_type]
        self.assertIsNone(review_result(HEAD, reviews)[0])

    def test_latest_blocking_review_overrides_previous_success(self):
        reviews = [
            review(HEAD, "Resolve issues before merging", timestamp="2026-01-01T00:01:00Z"),
            review(HEAD),
        ]
        self.assertEqual(review_result(HEAD, reviews)[0], "failure")

    def test_dismissed_latest_review_does_not_reinstate_earlier_approval(self):
        reviews = [review(HEAD), review(HEAD, review_id=2, state="DISMISSED")]
        self.assertEqual(review_result(HEAD, reviews)[0], "action_required")

    def test_recognized_current_review_can_pass(self):
        self.assertEqual(review_result(HEAD, [review(HEAD)])[0], "success")

    def test_unrecognized_review_requires_action(self):
        self.assertEqual(review_result(HEAD, [review(HEAD, "Other text")])[0], "action_required")

    def test_success_in_review_body_cannot_override_the_verdict(self):
        current = review(HEAD, "Resolve issues before merging")
        current["body"] += "\n\nEarlier review: **No blocking issues noticed**"
        self.assertEqual(review_result(HEAD, [current])[0], "failure")

    def test_unknown_prefixed_verdict_cannot_pass(self):
        current = review(HEAD)
        current["body"] = current["body"].replace(":white_check_mark:", "Unrelated verdict:")
        self.assertEqual(review_result(HEAD, [current])[0], "action_required")

    def test_blocking_review_state_rejects_successful_text(self):
        self.assertEqual(review_result(HEAD, [review(HEAD, state="CHANGES_REQUESTED")])[0], "failure")


class GitHubTests(unittest.TestCase):
    @patch("codacy_review_gate.installation_token")
    def test_shared_workflow_and_codacy_identities_cannot_configure_the_publisher(self, mint):
        for app_id in ("15368", "56611"):
            with patch.dict(os.environ, {"REVIEW_GATE_APP_ID": app_id}):
                with self.assertRaisesRegex(ValueError, "dedicated"):
                    GitHub.from_environment()
        mint.assert_not_called()

    @patch("codacy_review_gate.request_json")
    @patch("codacy_review_gate.subprocess.run")
    def test_installation_token_limits_repository_and_permissions(self, signer, request):
        signer.return_value.stdout = b"signature"
        request.return_value = {"token": "test-token"}
        self.assertEqual(installation_token(APP, 3, 5, "/test/key"), "test-token")
        self.assertIn("/test/key", signer.call_args.args[0])
        path, jwt, method, payload = request.call_args.args
        self.assertEqual(path, "/app/installations/3/access_tokens")
        self.assertEqual(len(jwt.split(".")), 3)
        self.assertEqual(method, "POST")
        self.assertEqual(payload, {
            "repository_ids": [5],
            "permissions": {"checks": "write", "contents": "read", "pull_requests": "read"},
        })

    @patch("codacy_review_gate.request_json")
    def test_pagination_fetches_every_page_of_pulls_and_reviews(self, request):
        api = GitHub("example/repo", APP, "test-token")
        for path, query in (("/pulls", {"state": "open"}), ("/pulls/8/reviews", {})):
            with self.subTest(path=path):
                request.reset_mock()
                request.side_effect = [list(range(100)), [100]]
                self.assertEqual(list(api.paginate(path, **query)), list(range(101)))
                pages = [item.args[0] for item in request.call_args_list]
                self.assertTrue(pages[0].endswith("per_page=100&page=1"))
                self.assertTrue(pages[1].endswith("per_page=100&page=2"))

    @patch("codacy_review_gate.request_json")
    def test_pagination_reads_check_runs_from_the_nested_response(self, request):
        api = GitHub("example/repo", APP, "test-token")
        request.side_effect = [{"check_runs": list(range(100))}, {"check_runs": [100]}]
        self.assertEqual(list(api.paginate("/checks", items_key="check_runs")), list(range(101)))


class ReconciliationTests(unittest.TestCase):
    def test_filters_open_mergeable_current_pulls_and_groups_shared_merge(self):
        eligible = [pull(2), pull(3)]
        api = fake_api()
        api.paginate.return_value = [
            pull(1, draft=True), *eligible, pull(4, base="other"),
            pull(5), pull(6), pull(7), pull(8),
        ]
        routes = {
            "/pulls/2": eligible[0], "/pulls/3": eligible[1],
            "/pulls/5": pull(5, mergeable=None, merge=None),
            "/pulls/6": pull(6, mergeable=False),
            "/pulls/7": pull(7, state="closed"),
            "/pulls/8": pull(8, head="new-head"),
            "/branches/main": {"commit": {"sha": "base-tip"}},
            f"/git/commits/{MERGE}": {"parents": [{"sha": "base-tip"}, {"sha": HEAD}]},
        }
        api.request.side_effect = routes.__getitem__
        self.assertEqual(pull_candidates(api), ({MERGE: eligible}, {HEAD, "new-head"}))
        api.paginate.assert_called_once_with("/pulls", state="open")

    def test_shared_merge_requires_a_successful_review_for_every_pull(self):
        api = fake_api()
        items = [pull(2), pull(1)]
        for verdict, expected in (
            (None, None), ("Worth a closer look", "action_required"),
            ("Resolve issues before merging", "failure"), ("No blocking issues noticed", "success"),
        ):
            with self.subTest(verdict=verdict):
                api.paginate.side_effect = [[review(HEAD)], [] if verdict is None else [review(HEAD, verdict)]]
                result, summary = check_decision(api, items)
                self.assertEqual(result, expected)
                self.assertTrue(summary.startswith("PR #1:"))
                self.assertIn("PR #2:", summary)

    def test_reconcile_fetches_reviews_and_publishes_pending_for_exact_merge(self):
        api = fake_api()
        api.paginate.side_effect = [[pull(8)], [], []]

        def request(path, method="GET", payload=None):
            if method == "POST":
                self.assertEqual(path, "/check-runs")
                self.assertEqual(payload["head_sha"], MERGE)
                self.assertEqual(payload["status"], "in_progress")
                return None
            return {
                "/pulls/8": pull(8),
                "/branches/main": {"commit": {"sha": "base-tip"}},
                f"/git/commits/{MERGE}": {"parents": [{"sha": "base-tip"}, {"sha": HEAD}]},
            }[path]

        api.request.side_effect = request
        self.assertFalse(reconcile(api))
        self.assertEqual(api.paginate.call_args_list[:2], [
            call("/pulls", state="open"), call("/pulls/8/reviews"),
        ])
        self.assertEqual(api.request.call_args.args[:2], ("/check-runs", "POST"))

    def test_unrelated_pull_api_failure_does_not_prevent_revoking_dismissed_review(self):
        api = fake_api()
        api.paginate.side_effect = [
            [pull(9, head="unrelated-head"), pull(8)],
            [review(HEAD, state="DISMISSED")],
            [check_run("completed", "success")],
        ]

        def request(path, method="GET", payload=None):
            if path == "/pulls/9":
                raise IncompleteRead(b"truncated")
            if method == "PATCH":
                self.assertEqual((path, payload["conclusion"]), ("/check-runs/42", "action_required"))
                return None
            return {
                "/pulls/8": pull(8),
                "/branches/main": {"commit": {"sha": "base-tip"}},
                f"/git/commits/{MERGE}": {"parents": [{"sha": "base-tip"}, {"sha": HEAD}]},
            }[path]

        api.request.side_effect = request
        with self.assertLogs("codacy_review_gate", "WARNING"):
            self.assertTrue(reconcile(api))
        self.assertEqual(api.request.call_args.args[:2], ("/check-runs/42", "PATCH"))

    def test_check_does_not_pass_for_a_merge_with_an_unverified_sibling(self):
        api = fake_api()
        api.paginate.side_effect = [
            [pull(8), pull(9)], [review(HEAD)], [],
        ]
        routes = {
            "/pulls/8": pull(8),
            "/pulls/9": pull(9, mergeable=None, merge=None),
            "/branches/main": {"commit": {"sha": "base-tip"}},
            f"/git/commits/{MERGE}": {"parents": [{"sha": "base-tip"}, {"sha": HEAD}]},
        }
        api.request.side_effect = lambda path, method="GET", payload=None: routes[path] if method == "GET" else None
        self.assertTrue(reconcile(api))
        path, method, payload = api.request.call_args.args
        self.assertEqual((path, method, payload["status"]), ("/check-runs", "POST", "in_progress"))
        self.assertNotIn("conclusion", payload)

    def test_unknown_mergeability_revokes_success_on_verified_merge_commit(self):
        api = fake_api()
        api.paginate.side_effect = [
            [pull(8)], [review(HEAD)], [check_run("completed", "success")],
        ]
        routes = {
            "/pulls/8": pull(8, mergeable=None),
            "/branches/main": {"commit": {"sha": "base-tip"}},
            f"/git/commits/{MERGE}": {"parents": [{"sha": "base-tip"}, {"sha": HEAD}]},
        }
        api.request.side_effect = lambda path, method="GET", payload=None: routes[path] if method == "GET" else None
        self.assertTrue(reconcile(api))
        path, method, payload = api.request.call_args.args
        self.assertEqual((path, method, payload["conclusion"]), ("/check-runs/42", "PATCH", "action_required"))


class PublishCheckTests(unittest.TestCase):
    def test_ignores_checks_published_by_any_other_app(self):
        api = fake_api()
        api.paginate.return_value = [check_run("completed", "success", app=15368)]
        publish_check(api, MERGE, None, "Waiting.")
        api.paginate.assert_called_once_with(
            f"/commits/{MERGE}/check-runs", items_key="check_runs",
            check_name=CHECK_NAME, app_id=APP, filter="all",
        )
        path, method, payload = api.request.call_args.args
        self.assertEqual((path, method, payload["name"], payload["head_sha"], payload["status"]),
                         ("/check-runs", "POST", CHECK_NAME, MERGE, "in_progress"))
        self.assertNotIn("conclusion", payload)

    def test_completes_an_in_progress_check_for_each_terminal_outcome(self):
        for outcome in ("success", "failure", "action_required"):
            with self.subTest(outcome=outcome):
                api = fake_api()
                api.paginate.return_value = [check_run("in_progress", None)]
                publish_check(api, MERGE, outcome, "Resolved.")
                api.request.assert_called_once()
                path, method, payload = api.request.call_args.args
                self.assertEqual((path, method), ("/check-runs/42", "PATCH"))
                self.assertEqual((payload["status"], payload["conclusion"]), ("completed", outcome))

    def test_dismissal_updates_the_previously_successful_check_in_place(self):
        api = fake_api()
        api.paginate.return_value = [check_run("completed", "success")]
        publish_check(api, MERGE, "action_required", "Dismissed.")
        path, method, payload = api.request.call_args.args
        self.assertEqual((path, method, payload["conclusion"]), ("/check-runs/42", "PATCH", "action_required"))

    def test_revokes_existing_success_when_its_review_is_no_longer_current(self):
        api = fake_api()
        api.paginate.return_value = [check_run("completed", "success")]
        publish_check(api, MERGE, None, "Waiting.")
        api.request.assert_called_once()
        revoke = api.request.call_args.args
        self.assertEqual((revoke[0], revoke[1], revoke[2]["conclusion"]),
                         ("/check-runs/42", "PATCH", "action_required"))

    def test_unchanged_pending_and_terminal_results_do_not_modify_the_check(self):
        for status, result in (("completed", "success"), ("in_progress", None)):
            with self.subTest(result=result):
                api = fake_api()
                api.paginate.return_value = [check_run(status, result, summary="Same.")]
                publish_check(api, MERGE, result, "Same.")
                api.request.assert_not_called()


if __name__ == "__main__":
    unittest.main()
