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

### Second follow-up batch

Measured against `d67f8ba2cf3c1df57ab4aa607111b6f185e20723`, the final first-batch
revision with the Cobertura fixture assertions and schema default clause. The
revision had 58,530 duplicated lines out of 237,733 eligible lines.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-0cbd81eadadfbd1c`, `CM-fda50d44e9bbf37c`, `CM-3e885d5f1c507b00`, `CM-edb8d303241a086a`, `CM-3d80887a55a7df0b` | Field application fixtures now group confirmation, confidence, parse recovery and spelling escalation. |
| T010 | `CM-3c6aff13e99354cc`, `CM-0693c6bcc3b93fd5`, `CM-a71c42acb80eca05`, `CM-edb91fc08dd6a880`, `CM-b0cae047a3332f15` | Session runner fixtures group terminal acceptance, delivery and restore scenarios. Across both changes, all 44 original test declarations and their theory rows were retained, and all 4,908 Dialogs tests passed locally. |
| T011 | `CM-8b9d6392d129dc61`, `CM-cd6b4fb9f5bab780` | The telemetry result has separate six-argument acceptance and single-argument rejection constructors. All 342 Forms tests and 24 JSONL Store tests passed. |
| T011 | `CM-1159465181ffa9ae`, `CM-0a2000f275fe6c1e` | MDA policy validation passes an issue target with the variable path and issue details. Parameter counts drop from 11 to 5 and from 10 to 4. All 634 MDA Contracts tests passed. |

The count falls from 566 to 552, with zero new or worsened findings and zero
parse errors. Duplicated lines fall to 57,949 out of 237,395 (24.41%).
Clone groups fall from 4,627 to 4,594.

### Third follow-up batch

The comparison base is `9175df47b34ce9629c45dde8e46c70e9036a27ae`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-c22255b7c3f162b0`, `CM-12a76910f039c8a8`, `CM-8b6134fdcc71d1b8`, `CM-7faeb2f31caf133b` | Continuous segment stream scenarios are organized around capture and tracing, session recovery and disposal. The 14 facts share an xUnit collection. All 2,161 Speech Runtime tests passed with MicroSharp 0.5.1. |
| T011 | `CM-282b26b66c805a49`, `CM-de4cce6899d9b0f6`, `CM-674c2fe3da2278fe` | Form-surface tests follow the production projection responsibilities and reuse the existing contract fixture. All 129 Contracts tests passed. |

The count falls from 552 to 545, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 57,949 to 57,932 out of 237,411 eligible
lines (24.40%). Clone groups fall from 4,594 to 4,593.

### Open batches

- T010 has 456 original findings open. The next runtime slice is
  `TextToSpeechPlaybackRunner` (`CM-67f5d250b45f29c2`, `CM-dc4150be56001f03`,
  `CM-67a2c17336b2a1d9`, `CM-2dedd3d918ee0186`). Inspect playback lifetime and
  dependency ownership before changing the constructor. Preserve cancellation,
  state transitions and the normal entry point, and run the Speech Runtime and
  Chromium playback suites.
- T011 has 89 original findings open. The next service slice is
  `DeepgramPrerecordedTranscriptionDiagnostics` (`CM-ac154bf335bfd823`,
  `CM-8f7bb174d80c650b`). Group the existing request and result diagnostics while
  preserving logging event IDs and fields. Run the Deepgram test suite. The
  remaining Forms logger findings and other subsystem items are in the inventory.
