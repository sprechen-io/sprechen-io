# Tasks — Versioned runtime contracts

**Inputs** — [Specification](spec.md), [implementation plan](plan.md) and [28-ID findings mapping](findings.md).

**Owner** — Alexander Bleissem owns each task and its acceptance evidence.

**Status** — Implementation pending. Check boxes record future implementation completion. VC identifiers belong to this feature. Inherited T010 and T011 retain their meaning in the source inventory.

## Phase 1 — Baseline and release boundaries

- [ ] **VC001 — Freeze baselines and build the consumer manifest.** Pin the independent pre-migration source revision and the last deployed good build. Save the analyzer tuple join, the project and friend graph, resolved source/binary callers, package and image provenance, and matched baseline API, behavior and discovery snapshots. Use [release decisions](plan.md#release-boundary-and-version-decision) and the current [findings mapping](findings.md). Exit when every row is accounted for and unknown external ownership is resolved or blocks release.
  **Release block.** The release owner still needs to confirm independently built consumers, disposition the seven friend-assembly names absent from the source build, and approve immutable last healthy packages, images and browser assets with rollback owners. Repository-local work packages use the reviewed source baseline while release and activation remain blocked.
- [ ] **VC002 — Freeze the scoped API diff and parity cases.** Depends on VC001. Enumerate every old signature and its replacement or intentional removal, including implicit/static calls, DI interfaces, test constructors and Moq expressions. Freeze the grouped-input shapes and record normalized expected outputs using [verification](plan.md#verification). Exit when each old symbol and every baseline scenario has an expected candidate counterpart.

## Phase 2 — Migrate form surfaces and speech contracts

- [ ] **VC003 [US1] — Split voice dialog settings.** Depends on VC002. Replace `VoiceDialogSettingsExtensions.cs` with the four scoped settings owners and migrate selection, dialog and MDA preflight callers and tests. Verify the full defaults and merge matrix. [Finding rows](findings.md#vc003--voice-dialog-settings).
- [ ] **VC004 [US1] — Group V1 surface construction.** Depends on VC002. Replace the two scoped constructor signatures in `FormSurfaceField.cs` and `FormSurfaceSnapshot.cs`. Migrate projection, assembly, presenter, silent observation and test construction. Verify V1 serialization, schema and rendering. [Finding rows](findings.md#vc004--form-surface-construction).
- [ ] **VC005 [US2] — Cut over final transcription end to end.** Depends on VC002. Change `ISpeechToTextService` and `ISpeechToTextProvider` in Service.Abstractions with Core, Deepgram, Application, gRPC endpoint tests and direct friend tests. Remove the three final-transcription extensions. Verify interface dispatch and provider options. [Finding rows](findings.md#vc005--service-and-provider-transcription).
- [ ] **VC006 [US2] — Cut over form value capture end to end.** Depends on VC002. Change both methods of `IFormVoiceCommandSpeechService` in DialogRuntime.Contracts with VoiceRuntime, VoiceInteraction, RecordingSpeechService and all fixtures and mocks. Verify distinct retrying and single-attempt behavior with cancellation and telemetry. [Finding rows](findings.md#vc006--form-capture-and-test-doubles).
- [ ] **VC006a [US2] — Narrow the read-only field speech dependency.** Depends on VC006. Route ordinary output through a scoped method group on the resolved speech service. Verify same-scope identity, independent scopes, configured overrides, privacy, cancellation, declaration categories, replay and public ABI. Requires independent architecture acceptance before VC016.

## Phase 3 — Migrate dialog outcomes and prompt ownership

- [ ] **VC007 [US3] — Group silent-input replacement identity.** Depends on VC002. Replace the eight-argument `FormSilentInputTransactionRequest.Replace` and migrate the reducer and transaction tests. Check the six-parameter private constructor and preserve transaction and validation semantics. [Finding rows](findings.md#vc007--silent-input-replacement).
- [ ] **VC008 [US3] — Split dialog result factories.** Depends on VC002 and VC007. Move the 11 factories from `VoiceCommandDialogResult.cs` to lifecycle, navigation, preferences and silent-input owners. Migrate VoiceInteraction, VoiceCommands, Orchestration and fixtures. Compare every result field and downstream reducer action. [Finding rows](findings.md#vc008--dialog-results).
- [ ] **VC009 [US3] — Split dialog flow prompt text.** Depends on VC002. Move all 41 declarations from `FormDialogFlowPromptTextResolver.cs` to the six prompt owners, consolidating equivalent overloads through the new call shapes. Migrate Orchestration, VoiceInteraction and Runtime tests. Compare resource identity, resolved copy and defaults. [Finding rows](findings.md#vc009--dialog-flow-prompt-text).
- [ ] **VC010 [US3] — Group command localization policy.** Depends on VC002. Migrate the constructor in `ResolvedGlobalCommandDefinition.cs`, both catalog projections and tests of command matching and discovery. Compare strict locale, override precedence and spoken-form separation. [Finding rows](findings.md#vc010--global-command-localization).
- [ ] **VC011 [US3] — Group task-card completion state.** Depends on VC002. Replace `TaskCardMismatchAssessor.Assess` and migrate the task-completion resolver and tests. Compare each assessment class and evaluation reason. [Finding rows](findings.md#vc011--task-card-assessment).
- [ ] **VC012 [US3] — Split confirmation prompts and group constraint rendering.** Depends on VC002. Move cancellation, value confirmation, and commit/readback feedback out of `FormConfirmationPromptBuilder.cs`. Migrate `FormConstraintViolationPromptFormatter.cs` to explicit rendering input. Update presenters, cancellation, errors and prompt/privacy tests. [Finding rows](findings.md#vc012--confirmation-and-constraint-prompts).
- [ ] **VC013 [US3] — Split digits, feedback and spelling prompts.** Depends on VC002. Migrate the three broad prompt builders, their production callers and friend fixtures with their new owner and call shapes. Pin wording and masking parity for digits, spelling and fallback or contract copy. [Finding rows](findings.md#vc013--digits-feedback-and-spelling-prompts).

## Phase 4 — Migrate selection and wake construction

- [ ] **VC014 [US4] — Group selection intents, launch and provider roles.** Depends on VC003 for selection settings callers and VC002. Replace all three overloaded-arity constructors in SelectionRuntime and migrate both form and catalog definition factories, route owners and test construction. Validate both rules for each shared constructor. [Finding rows](findings.md#vc014--selection-runtime).
- [ ] **VC015 [US4] — Group wake guidance and feedback.** Depends on VC009 for wake and microphone prompt callers and VC002. Replace the WakeRuntime constructors and migrate Orchestration plus Runtime and Dialogs fixtures. Compare escalation, cancellation, interaction signals and omitted reporter behavior. [Finding rows](findings.md#vc015--wake-runtime).


- [x] **VC015a — Decouple wake miss feedback from diagnostic delivery.** Planned at regular priority. Alexander Bleissem owns the delivery decision. The [wake miss handler](../../src/voice-assistant/Sprechen.VoiceAssistant.WakeRuntime/Dialogs/SpeechAssistant/WakeWordMissOutcomeHandler.cs) awaits the [registered browser reporter](../../src/speech/Sprechen.Speech.App.BrowserInfrastructure/Extensions/BrowserDiagnosticsRegistration.cs), which awaits its [HTTP POST](../../src/speech/Sprechen.Speech.App.BrowserInfrastructure/Services/HttpWakeMissDiagnosticsReporter.cs). A controlled held response delayed the earcon, outcome publication and miss completion on both VC015 trees. This follow-up has its own acceptance and architecture review. VC016 verifies the existing wake order.
  **Before implementation.** Decide the allowed timing and delivery contract for the diagnostic event, including bounded memory, cancellation and close semantics, acceptable drops, retry and privacy. Then prototype the smallest change that preserves the agreed diagnostic and disposal behavior.
  **Acceptance.** Use the real browser registration and a controlled HTTP handler. While the response is pending, the wake outcome and feedback must occur exactly once without an unbounded delay. Verify normal completion, application cancellation, repeated calls, disposal and unavailable transport. Compare telemetry payloads and correlation, confirm participant speech is absent, and run the existing capture and Chromium suites.
  **Result.** The reporter owns one optional in-flight request per browser scope. The controlled response reproduced the baseline stall and verified progression after the change. The two architecture reviews and the follow-up admission and cancellation tests are recorded in [the linked verification](../003-codemetr-architecture-followup/research.md#assigned-follow-up--wake-context-and-delivery-verification).

## Phase 5 — Validate and cut over

- [ ] **VC016 [US5] — Verify one complete candidate.** Depends on VC003–VC015 and VC006a. Run the [build, diff, metric and CI gates](plan.md#verification) on one candidate revision. Attach the consumed artifact and compiler evidence, test and browser results, Codacy status and exact ID ledger. Exit only when all criteria pass.
- [ ] **VC017 [US5] — Rehearse and finalize the matched release.** Depends on VC016 and the release inventory from VC001. Build the complete artifact set, rehearse activation and previous-build restore, verify both smoke passes and record the no-go conditions and actual owners. [Cutover and rollback](plan.md#cutover-and-rollback).
- [ ] **VC018 [US5] — Activate the coordinated release.** Depends on VC017 and separate release authorization. Activate the manifest as one cutover, run smoke and compare health, versions and telemetry. Restore the prior build set if any rollback trigger fires. Record final artifact identities and the disposition of all 28 IDs.

## Dependencies & Execution Order

VC001 → VC002 establishes the frozen scope. VC003–VC013 may be designed independently after VC002 except that VC007 precedes VC008 for the silent-input result contract. VC014 consumes VC003 and VC015 consumes VC009. Sequence edits where packages share files, particularly VoiceInteraction, Orchestration, DialogRuntime.Contracts and test fixtures. Apply each interface change, its implementations and its callers as a single change set. Merge the work packages into one candidate before VC016. VC006a follows VC006 and joins the same candidate after independent acceptance. VC016 → VC017 → VC018 are sequential gates.

## Implementation Strategy

Use focused suites to validate each work package as it lands in the candidate. The first releasable increment contains all five stories and every mapped retirement. Keep the migration and its validation independent of any capture feature integration branch, release or acceptance decision.
