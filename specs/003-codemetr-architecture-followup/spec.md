# Feature Specification — Codemetr architecture follow-up

**Feature** — `003-codemetr-architecture-followup`

**Status** — Ready for implementation

**Input** — The owner requested implementation of the GitHub architecture review with Spec Kit. The baseline is `5a9995b343f4a0d1523408ab98a33437bdce8462`.

## User scenarios and testing

### US1 — Open another form through the existing navigation link (P1)

Users can open a form from the navigation model. The link encodes the application, form and language in that order. Study state stays on the study route.

Independent test. Build a link through `FormNavigationModel.BuildFormUrl` with study fields populated and identifiers containing spaces and ampersands. Assert the exact `app`, `form` and `lang` query and URI escaping.

### US2 — Keep distinct form and application exits (P1)

Voice users can return to the form picker or application picker. Each operation reports its own navigation kind and carries the correct abandoned outcome, context and recorded values.

Independent test. Exercise both factories with padded, blank and null form IDs. Verify the result kind, validation and the original immutable values map.

### US3 — Diagnose a gRPC provider failure (P1)

Operators receive rate-limit diagnostics from the existing speech gRPC logging category. The service registers the logger once for the endpoint helpers. Helpers operate on a logger without knowing the gRPC facade type.

Independent test. Resolve the real mapper through service registration with a category-specific logging filter. A rate-limit warning must use the existing category and correlation value, and the RPC error must remain coded as resource exhausted.

## Requirements

- **FR-001** `FormNavigationModel.BuildFormUrl` MUST supply only the application ID, form ID and language to the URL builder. Preserve the existing route and query encoding.
- **FR-002** `VoiceCommandNavigationResults` MUST share the construction for the two picker exits behind their current public methods. Preserve validation order, trimming, null behavior, result fields and map identity. Keep the dedicated switch-form behavior.
- **FR-003** The eight gRPC helpers that consume the service logger MUST resolve the existing logging category through host composition. Keep helper singleton lifetimes, logging filters, messages, levels, correlation and RPC errors.
- **FR-004** Verify the three contracts through their normal entry points, the affected test suites and a full-source comparison with Codemetr.CSharp 0.6.0 using equivalent settings.

## Success criteria

- **SC-001** The Forms URL-builder cycle and the ten-type gRPC cycle disappear from the observed source graph. The comparison reports no newly cyclic or expanded group.
- **SC-002** The two picker factories use one private implementation. The exact URL, navigation result and category-filtered gRPC regression tests pass.
- **SC-003** The full-source comparison has zero standard findings and syntax errors, and fewer duplicated code lines overall.

## Second batch — Telemetry composition and language state

**Baseline** — `29ba26120b36dea0df86e061c0a28a1f10ecedae`, measured with Codemetr.CSharp 0.8.0.

### US4 — Read telemetry under the established logging category (P1)

Operators continue to receive outbox records under the existing Voice Assistant telemetry category. The outbox and its state accept a logging capability from composition. The prerecorded Deepgram diagnostics likewise receive their logger from the client that owns the category. The speech capture trace and surface feedback helper likewise receive their loggers from registration or their caller. Diagnostic helpers have no dependency on those caller types.

**FR-005** Preserve scoped composition, category filtering, levels, event payloads, and delivery and recovery behavior. Prove the outbox category with the actual service registration and a filtered provider, using an enqueued task record. Deepgram keeps using the typed logger resolved when the client is constructed.

### US5 — Exercise the shipped language state in behavior tests (P2)

Voice assistant tests for language selection, politeness, and wake flows instantiate the same language state used by the app. Each scenario retains its own instance, initial values, subscriptions, and assertions.

**FR-006** Replace the parallel Behavior test implementation with the existing production class. Keep test discovery and the affected behavior outcomes.

### US6 — Share whole-word boundaries between matching and command scoring (P2)

A command is found at the first whole-word or whole-phrase occurrence in normalized text. An earlier partial occurrence is ignored. The command scorer uses that position to retain its existing exact, prefix, suffix and infix scores.

**FR-007** Keep ordinal matching and the existing space and text boundaries in one implementation. The boolean matcher and the command scorer must use that implementation. The lookup returns `-1` for an empty pattern or when no complete occurrence exists.

### US7 — Retain spoken and numeric date boundaries (P2)

The common spoken-date input helper owns the bounds used by the German and English parsers. Four-digit numeric input is parsed independently.

**FR-008** Keep the inclusive 1900–2100 bounds for spelled-out years and preserve existing handling of four-digit input and locale-specific dates.

### Acceptance

- **SC-004** The original cyclic groups in telemetry, Deepgram diagnostics, active capture tracing, and capture surface feedback disappear. A filtered provider receives the same structured record under the established category. The affected outbox, runtime, app, and provider suites pass.
- **SC-005** The cross-file `UserLanguageState` clone disappears. All existing Behavior cases retain their disposition.
- **SC-006** Both full source snapshots use the same Codemetr version and clone threshold. The candidate introduces no new type or namespace cycle, standard violation, or syntax error. Report the scope of any remaining architecture observations.
- **SC-007** The shared lookup returns the expected index for repeated occurrences, multiword phrases, a prefix and suffix, and an absent or empty pattern. The detected clone disappears and the existing command parser tests pass.
- **SC-008** The shared helper accepts the two inclusive boundaries and rejects spelled-out years immediately outside them. Numeric parsing accepts all four values. The former temporal parser cycle disappears.

## Assigned follow-up — Wake context and Forms CQRS

### US8 — Keep wake setup at the assistant effect boundary (P2)

The assistant effect builds the wake input for the selected language. Wake execution consumes that input and publishes the same outcomes. Prompt lookup and diagnostics keep using the current session inputs and cancellation boundary.

- **FR-009** The execution adapter MUST have no dependency on the assistant context. Keep effect invocation, explicit and default politeness, guidance thresholds, signals, diagnostics and cancellation behavior.
- **SC-009** The four-type wake-context group is absent from the source graph. The existing wake runtime and Behavior suites pass.

### US9 — Verify ownership of the Forms namespace edges (P2)

Maintainers can explain both directions of the namespace dependencies in the FormEngine project. Dependency changes require a source-backed finding about responsibility or behavior.

- **FR-010** Account for every member of the seven-namespace group with resolved source edges. Correct confirmed ownership issues and verify affected form behavior.
- **SC-010** The edge dispositions are reproducible from the pinned source and the actual FormEngine build.
