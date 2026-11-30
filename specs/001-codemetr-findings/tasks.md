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

These tasks use the full Codemetr inventory at the commit in [plan.md](plan.md). The
GitHub project maintainer owns prioritization. Run each affected subsystem's own test
project. Compare rule, symbol, value and matched source spans using the same CLI.

- [ ] T010 [US3] Topic batch for speech and voice assistant inherited fixture and runtime findings. Start with the most duplicated setup and the longest test classes. Close only when each selected entry has a measured disposition and affected tests pass.
- [ ] T011 [US3] Topic batch for inherited contracts, forms, MDA, service, web and telemetry findings. Start with the production complexity findings. Close only when reviewed entries have a measured disposition and affected tests pass.
