# Tasks: Codemetr findings on the capture integration

## Baseline

- [x] T001 Bind Codemetr 0.4.1 full-tree results to the GitHub integration and main commits.
- [x] T002 Run the original focused capture and microphone tests on the integration tip.

## US1: Capture test organization

- [x] T003 Split package capture integration behavior and allocation scenarios. Resolve coupling, maintainability and public-method findings in `PackageMicrophoneCaptureIntegrationTests.cs`.
- [x] T004 Move pause ordering and release retry coverage into the corresponding lifecycle test groups. Resolve the branch coupling increases in `SpeechAssistantLifecycleTests.cs` and `SpeechCaptureLocalSessionLifecycleTests.cs`.
- [x] T005 Separate the speech capture-client test responsibilities and reuse their setup. Resolve the size increase in `SpeechCaptureClientTests.cs`.

## US2: Capture runtime boundaries

- [x] T006 Reduce the two parameter findings in `ActiveCaptureAttemptFlow.cs` and the associated attempt forwarding.
- [x] T007 Remove the duplicate ring dependency from `ActiveSegmentCoordinator.cs` by moving the cursor reset to the backlog reader.

## US3: Measured duplication

- [x] T008 Consolidate repeated setup and inputs in affected test scenarios when they have shared ownership.
- [x] T009 Verify the .NET tests, the full-source findings delta and the full-source clone and line counts.

## Follow-up batches for inherited findings

[The inherited inventory](inherited-findings.tsv) binds 575 stable finding IDs to the
original 0.4.1 measurement at `dfcb81b629b54e66c25da97dc8710125e4b3c849` and to
GitHub `main` at `1d603f3a75f408d1d11010cd49190e110979803b`. The original
candidate has the same tracked C# paths and content as the merged target at
`0263bcce4332a9585a25e9d59188ef79cc1abea8`. Inventory rows are historical.
Use the dispositions below to identify work still open. Alexander Bleissem owns
both tasks. Compare the full-tree 0.4.1 measurements and run the tests for every
affected subsystem before accepting each batch.

- [ ] T010 [US3] Topic batch for speech and voice assistant inherited fixture and runtime findings. Start with the most duplicated setup and the longest test classes. Close only when each selected entry has a measured disposition and affected tests pass.
- [ ] T011 [US3] Topic batch for inherited contracts, forms, MDA, service, web and telemetry findings. Start with the production complexity findings. Close only when reviewed entries have a measured disposition and affected tests pass.

### First follow-up batch

Compared the full candidate tree with `5488143e339b7879b75d307a1da635f4ca4bead2`
after the package and playback changes. The batch resolves 9 findings and improves
2 remaining values. It adds no threshold findings or parse errors.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-629838bf14be3c1a`, `CM-363c3cdedf833c26`, `CM-4b16e40e078d44c1`, `CM-d7fa8d7a27c70993`, `CM-e13141322c1b953d` | Recorder and microphone gate scenarios now have focused fixtures. All 59 facts and two theories with nine data rows retain their assertions. All 2,156 Speech Runtime tests passed against the pre-upgrade packages. |
| T011 | `CM-91f9724f07769963`, `CM-231c663285e48bdc` | Schema validation separates nested schemas from literal values. The walker drops from 41 to 18, with 20 in the literal validator. Shared event input data reduces payload builder complexity from 30 to 3. All 342 Forms tests passed. |
| T011 | `CM-151260335e67a465`, `CM-364c2aae20b3fd3c` | One traversal object owns each form-surface projection. Parameter counts drop from 10 to 1 and from 9 to 2. All 129 Contracts tests passed. |

The count falls from 575 to 566. Duplicated lines fall from 58,696 of 237,741
(24.69%) to 58,530 of 237,729 (24.62%). Clone groups fall from 4,655 to 4,627.

### Open batches

- T010 has 470 original findings open. Continue with the field-application and
  session-runner fixtures in `Sprechen.VoiceAssistant.Dialogs.Tests`. Retain all
  scenario assertions and run the Dialogs suite before accepting the batch. Then
  take the next fixture or runtime owner from the speech and voice-assistant rows.
- T011 has 96 original findings open. Continue with the two constructor findings
  in `EvaluationTelemetryEnvelopeBuildResult` and the two parameter findings in
  `EffectiveSensitiveDataPolicyPreflightMapper`. Verify the Forms and telemetry
  suites for the envelope and MDA validation suites for the policy mapper. The
  remaining Forms logger findings stay with T011, including its maintainability
  score (0 to 4) and length (735 to 728).
