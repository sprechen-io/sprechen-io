# Feature Specification — Versioned runtime contracts

**Feature** — `002-versioned-runtime-contracts`

**Created** — 2026-11-30

**Status** — Finalized for implementation planning

**Decision owner** — Alexander Bleissem

**Input** — Maintainer-approved breaking CLR API cutover for all 28 measured runtime contract findings.

## User Scenarios & Testing

### US1 — Keep form projections and settings behavior stable (P1)

Forms, voice and preflight maintainers use responsibility-specific settings APIs and construct form fields and snapshots through grouped inputs. Form authors and users see the same configuration and presentation.

**Independent test** — Run the MDA, Contracts, Forms, Speech form surface and Voice App cases for omitted and explicit settings, projection, rendering and round trips.

1. Given missing, inherited and explicit settings, when preflight and runtime resolve them, then the same values, precedence and defaults apply.
2. Given identical form data and snapshot state, when the new constructors build the V1 records, then rendering and the V1 wire representation match the previous build.

### US2 — Keep transcription and capture behavior stable (P1)

Service and voice maintainers migrate both sides of transcription and form capture together, including provider implementations, concrete friend callers and test doubles. Users get the same capture, recognition and playback outcomes.

**Independent test** — Exercise the service and provider with captured arguments and verify retrying and single-attempt capture with the runtime and strict test doubles.

1. Given identical chunks, MIME, language, recognition profile, keyterms and diagnostic context, when the new service passes a request to the provider, then the provider receives equivalent options, yields the same result and honors cancellation.
2. Given silence, recognizer failure or a successful transcript, when either capture operation runs, then attempt count, callbacks, playback, trace and outcome match its old behavior.

### US3 — Keep dialog decisions and prompts stable (P1)

Dialog maintainers use distinct result factories and prompt owners for the relevant user journey. Users hear the same prompts and keep the same lifecycle, navigation, silent input and privacy behavior.

**Independent test** — Compare typed outcome and localized prompt cases for silent input, navigation, command localization, task completion, validation, confirmation, digits, feedback and spelling.

1. Given the same command, state and locale, when the migrated dialog handler runs, then result kind, data, copy and state transition match the previous build.
2. Given protected or non-disclosable input, when feedback, repair or readback is requested, then speech, UI and telemetry disclose exactly what the previous privacy rules allow.

### US4 — Keep selection and wake behavior stable (P1)

Selection and wake maintainers supply distinct prompt, launch and feedback inputs. End users see the same selection routes and wake recovery policies.

**Independent test** — Run form and catalog selection plus wake diagnostics and cooldown scenarios at both revisions using equivalent inputs.

1. Given candidate matches, invalid input, no input or unavailability, when selection runs, then intent handling, prompt routing, retry limits, trace defaults and cancellation match.
2. Given microphone failure and recovery sequences, when wake feedback runs, then reason-specific text, threshold, retry floor, backoff, signals and optional diagnostics match.

### US5 — Release the entire migration as one change (P1)

The release owner ships every replacement and consumer together from one source revision. The owner can restore the last known good build if a gate fails after activation.

**Independent test** — Check the complete release manifest against the source and installed version identities, then rehearse cutover and rollback using the same health and contract smoke scenarios.

1. Given a candidate with any old declaration, unresolved consumer, unexplained diff or missing verification result, the release stays blocked.
2. Given a verified candidate, the release switches the complete consumer set together. If health, asset coherence, contract smoke or privacy checks fail, the owner restores the complete prior build and reruns the smoke checks.

### Edge Cases

- Test omitted, explicit null, empty and blank inputs where the baseline distinguishes them. Check explicit false and zero overrides, dictionary comparers, copying and input validation order.
- Test protected values, masked and opted-in readback, optional trace and reporter inputs, and cancellation during playback and capture. Compare callback and event ordering.
- Test recognizer unavailability with and without its own prompt provider, missing localized or contract-provided text, strict and non-strict locale resolution, and the permission-denied retry floor.
- Exercise a failed cutover with an open browser session and in-flight capture. Restore matching server, browser assets and settings for the previous build.

## Requirements

### Functional Requirements

- **FR-001** — Implement the 28 measured items in the [findings mapping](findings.md). Preserve all inherited IDs, including both rule IDs when they refer to one constructor.
- **FR-002** — In the first release, remove the superseded CLR declarations and their old invocation paths. Migrate all direct, transitive, concrete, DI, reflection, method-group, extension, mock and friend-assembly consumers affected by those paths. The candidate contains zero compatibility overloads, wrappers, aliases, fallback routes or parallel legacy API for them.
- **FR-003** — Give field identity, display and input rules, snapshot identity and interaction state, and settings resolution and merge distinct ownership. Preserve MDA V1 DTOs, parameterless JSON construction, field and snapshot semantics and catalog defaults.
- **FR-004** — Keep service and provider transcription on the same request shape and form capture on a separate dialog request. Carry cancellation and all recognition options end to end. Preserve service lifetimes, provider dispatch, distinct retrying and single-attempt behavior and test-double behavior.
- **FR-005** — Give lifecycle, navigation, preference and silent-input outcomes distinct factory owners. Organize prompts by user journey and preserve the original result payloads, validation, text, locale, politeness, masking and defaults.
- **FR-006** — Separate selection launch policy from per-run context and prompt routes. Separate localized microphone guidance from escalation policy and group wake feedback dependencies by role. Preserve existing behavioral defaults and diagnostics.
- **FR-007** — Preserve runtime state transitions, validation and errors, privacy boundaries, serialized JSON and schema, HTTP and gRPC contracts, telemetry names, properties, correlation, redaction, ordering and configuration defaults outside the scoped CLR changes.
- **FR-008** — Produce a normalized API and behavioral diff across baseline and candidate, a clean all-project Release build, a current owner and consumer manifest, and evidence for the full .NET, Chromium and Codacy gates.
- **FR-009** — Verify the packaging and deployment graph before assigning the release version. Ship the matched producers and consumers as one build set and restore a previous matching build set on rollback.
- **FR-010** — Execute this migration independently of the capture feature integration. Keep `001-codemetr-findings`, unrelated runtime surfaces, wire versions and dependencies outside this change.

### Key Entities

- **Finding** — Inherited ID, measured declaration and rule, evidence, owning task, prerequisites and closure test.
- **Runtime request and settings values** — In-process CLR inputs used by the new entry points. Existing wire records retain their shape.
- **Cutover manifest** — Candidate and prior source revisions, package and artifact identities, consumers and owners, deployment and rollback steps, and verification results linked to the candidate revision.

## Success Criteria

### Measurable Outcomes

- **SC-001** — The ledger contains exactly 28 unique inherited IDs across 22 types with five T011 and 23 T010. All four shared constructors carry both IDs. A default whole-source Codemetr C# 0.4.1 scan reports zero residual scoped findings and zero new or worsened threshold findings on changed or replacement declarations.
- **SC-002** — All affected projects and available friend tests compile in a clean Release build. The normalized API diff matches the enumerated and reviewed additions and retirements exactly. It shows zero old entry points and zero unexpected removals.
- **SC-003** — Normalized behavioral diffs show zero unexplained differences in scenario outcomes, prompts, privacy, telemetry, V1 serialization, schema, transport and defaults. Expected V1 JSON and gRPC descriptors and route contracts match.
- **SC-004** — All repository .NET suites and both Chromium gates pass on the candidate. Codacy code analysis passes and coverage submission succeeds for that same revision. Existing relevant test cases and assertions retain their coverage.
- **SC-005** — The release manifest accounts for every affected package or deployable and every consumer. A rehearsal shows healthy cutover and complete prior-build restore with matching artifact identities and successful smoke checks. The first shipping build contains every migration.

## Assumptions and scope

The maintainer approved a source and binary breaking cutover for the listed CLR entry points and the interface or extension members that must change with them. The existing V1 wire contracts keep their version. This package defines the implementation and release gates. Product implementation, tests, publishing and deployment require a later authorized execution.

## VC015a — Deliver optional wake diagnostics off the response path

A wake miss still publishes its existing outcome and plays the applicable feedback while the browser is waiting for the diagnostic HTTP response. The report retains the endpoint, field names, session correlation and transcript-free payload.

- Admit one report per browser scope at a time. Drop a new report when a request is already in flight and resume admission when it completes. Delivery is best effort with no backlog or retry.
- A cancelled wake token prevents admission or cancels an admitted request. Disposing the scoped browser reporter closes admission and cancels its request.
- An unavailable diagnostic transport has no effect on feedback, event publication, or the next detection attempt.
