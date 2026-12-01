# Codacy AI review gate

The gate publishes a check for the current GitHub test merge commit. It uses
the latest review from the Codacy bot on the exact pull request head. A missing,
dismissed, or unfamiliar verdict cannot satisfy the check. If pull requests
share a test merge commit, every eligible pull request needs a successful
review.

## Register the publisher

Register a dedicated GitHub App under the repository organization and install
it on this repository only. Grant repository permissions for checks (write),
contents (read), and pull requests (read). Subscribe to pull request, pull
request review, and push events. Register the trusted publisher's HTTPS
endpoint as the app's webhook and set a webhook secret.

Deploy from a qualified commit outside of pull request workflows. Configure
these environment variables on the publisher.

| Variable | Value |
| --- | --- |
| `REVIEW_GATE_REPOSITORY` | `sprechen-io/sprechen-io` |
| `REVIEW_GATE_REPOSITORY_ID` | Numeric GitHub repository ID |
| `REVIEW_GATE_APP_ID` | Numeric ID of the dedicated GitHub App |
| `REVIEW_GATE_INSTALLATION_ID` | Numeric ID of its repository installation |
| `REVIEW_GATE_PRIVATE_KEY_FILE` | Readable file containing the App's private key |
| `REVIEW_GATE_WEBHOOK_SECRET_FILE` | Readable file containing the configured webhook secret |

Use a Python WSGI server and OpenSSL. Run one worker process so that check
updates are serialized. For example, with Gunicorn behind the HTTPS listener,
start the publisher with the following command.

```sh
gunicorn --chdir .github/scripts --workers 1 --bind 127.0.0.1:8000 \
  'codacy_review_webhook:create_application()'
```

The publisher verifies the signature and repository of each delivery.
A submitted, edited, or dismissed review wakes it immediately. It reads the
current GitHub data for every reconciliation. This makes duplicate and
out-of-order deliveries harmless. It also reconciles at startup and
periodically to recover from delayed deliveries. The private key and webhook
secret belong to the publisher host. The repository workflow runs the tests
with a read-only token.

Codacy's automatic review setting reviews the initial pull request head. Use
Codacy's Run Reviewer action after updating the head when another current
review is needed.

## Verify the required check before enabling it

Run the offline tests with:

```sh
python3 -m unittest discover -s .github/scripts -p 'test_codacy_review*.py'
```

On a qualifying pull request, verify the live check named `Codacy AI Review`
on the current test merge SHA and confirm that GitHub reports the dedicated
app as its source. Verify the pending state on a new head, success for a
current passing review, and the change to a blocking status after a review is
dismissed or replaced by a blocking review. Use these observations to qualify
the integration before adding the check to branch protection. Bind the required
check explicitly to the dedicated app's numeric ID and verify mergeability
with both passing and missing reviews.
