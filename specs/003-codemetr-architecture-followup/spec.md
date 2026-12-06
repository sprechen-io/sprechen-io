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
