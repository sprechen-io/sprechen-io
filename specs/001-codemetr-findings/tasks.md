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

### Fourth follow-up batch

The comparison base is `02a1b68d4c80f63467a2fb80879d84438eecf92a`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-67f5d250b45f29c2`, `CM-dc4150be56001f03`, `CM-67a2c17336b2a1d9`, `CM-2dedd3d918ee0186` | The playback lifetime owns the gate, cancellation and playback notifications. The stream client owns request construction and headers. Runner coupling drops from 44 to 36, instance fields from 11 to 6 and constructor parameters from 10 to 6. Shared PCM fixture setup keeps the existing assertions. All 2,161 Speech Runtime tests passed. |
| T011 | `CM-ac154bf335bfd823`, `CM-8f7bb174d80c650b` | Success and failure logging share the captured request details, preserving log templates, fields and timing. Parameter counts drop from 15 to 7 and from 12 to 5. All 202 Deepgram tests passed. |

The count falls from 545 to 539, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 57,932 to 57,928 out of 237,401 eligible
lines (24.40%). Clone groups remain at 4,593.

### Fifth follow-up batch

The comparison base is `0a8451e8049127a9dbdb5bf9ed51647c576c203b`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-5bf8cea5c1065f3a`, `CM-8d026bb8d1dd4214`, `CM-73bed31028db2f05`, `CM-f318fa90413bf80d`, `CM-15b0715e8e2758b6` | Form selection tests group selection, confirmation, evidence and input validation. Reusable fixtures own dialog wiring and catalog data. The 15 existing cases retain their assertions, inputs and serial execution. All 2,161 Speech Runtime tests passed. |
| T011 | `CM-5506979008e119ba`, `CM-bafd5e2075021fda`, `CM-b83aef0300730288`, `CM-bb27a3ad2e76bed6` | The Deepgram adapter tests group prerecorded successes and failures, live transcripts and stream cleanup. Shared test setup retains REST and WebSocket mock verification. All 20 adapter cases, including five theory rows, and all 202 Deepgram tests passed. |

The count falls from 539 to 530, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 57,928 of 237,401 (24.40%) to 57,380
of 237,120 (24.20%). Clone groups fall from 4,593 to 4,544.

### Sixth follow-up batch

The comparison base is `60599e7869a1f90924f97d17fd8fc134ca6b3a3b`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-c713664227adae40`, `CM-b372dabf174538d5`, `CM-0a0016fca41fa65a`, `CM-f62579f35db3f58b`, `CM-46166745b0889072` | Form-catalog tests group navigation, confirmation and language scenarios. Dialog wiring and scripted capture setup have shared fixtures. All 2,161 Speech Runtime tests passed. |
| T010 | `CM-4f095fb7bc84fab6` | The private capture and recognition path takes the existing capture request. Its parameter count falls from 10 to 4. All 4,908 Dialogs tests passed. |
| T011 | `CM-2b0d733f5f5c0f96`, `CM-49c6fbd00c787213`, `CM-79750994b5da66e3`, `CM-3816bbc12084881e` | Deepgram playback tests group synthesis, connections, cancellation, cleanup and rate limits. All 202 Deepgram tests passed. |
| T011 | `DUP-MDA-GENERATION-TARGETS` | Build the common namespace and output path from each schema target. The registry falls from 246 duplicated lines to zero. The ordered 41 target tuples and all 41 generated source files match exactly. All 634 MDA Contracts tests passed. |

The count falls from 530 to 520, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 57,380 of 237,120 (24.20%) to 56,693
of 236,658 (23.96%). Clone groups fall from 4,544 to 4,442. A syntax comparison
confirmed all 41 original test declarations, signatures and attributes in the two
moved fixtures.

### Seventh follow-up batch

The comparison base is `df44e484a3936d3e7071e6b5f658f5030d8a691a`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `DUP-VOICE-ANCHOR-PREP`, `DUP-VOICE-REPAIR-TELEMETRY` | The command flow owns shared anchor and prefix preparation for spelling, digits and set accumulation. Four single-field dialog tests reuse identical strict telemetry setup. All 2,161 Speech Runtime and 4,908 Dialogs tests passed. |
| T011 | `CM-260a56676f2227aa`, `CM-7699b662d383824e`, `CM-1ce1a20b2cd98810` | Forms event logger tests group envelope, diagnostics, interaction and task/navigation data around shared valid payloads. All 342 Forms tests passed. |
| T011 | `CM-2714ebec6bb4e937` | The internal prerecorded transcription method receives shared request options. Parameter count goes from 8 to 4. The public adapter entry point keeps its signature. All 202 Deepgram tests passed. |

The count falls from 520 to 516, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 56,693 of 236,658 (23.96%) to 56,562
of 236,579 (23.91%). There are 4,442 clone groups in both measurements. The
syntax comparison retained 106 test declarations, parameters and attributes.

### Eighth follow-up batch

The comparison base is `9a28c3dbac85898e84507cd7e57e539b656bbbb5`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-fba076e0f6a06b0c`, `CM-df4e3bada2051393`, `CM-b449e4aa2bb4060e`, `CM-2f2b0213ed435d83`, `CM-6561a7b926b81d34` | Selection runtime tests use focused fixtures and share capture, definition, prompt and evidence setup. The definition factory takes 7 parameters instead of 18. One xUnit collection keeps the scenarios serial. The syntax comparison retained all 32 test declarations, parameters and attributes. The 38 focused cases and all 2,161 Speech Runtime cases passed. |
| T011 | `CM-ccf6cc797b7eac04`, `CM-e400571f6abe45ef` | Catalog localization uses a language policy. Each compared catalog field owns its values and diagnostic metadata. Parameter counts drop from 8 to 6 and from 9 to 3. All 634 MDA Contracts tests passed. |
| T011 | `CM-9f5e4a00405d9043` | The audio stream writer takes the validated synthesis input and receives 7 arguments instead of 10. The existing sample rate test also checks a leading empty chunk. All 147 Service tests passed. |

The count falls from 516 to 508, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 56,562 of 236,579 (23.91%) to 56,075
of 236,329 (23.73%). Clone groups fall from 4,442 to 4,343.

### Ninth follow-up batch

The comparison base is `8527ca0cae8d2734c72cafc73f20adad65bbaaaa`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-0a18eab558408414`, `CM-4b92535c9391f6ab` | Three scoped capture collaborators share assembly and existing logging. The internal speech service constructor takes 5 rather than 9 arguments. Four test fixtures share the same service wiring without increasing measured coupling. All 2,161 Speech Runtime and 4,908 Dialogs tests passed. |
| T010 | `DUP-TEST-CATALOG-VOCABULARY` | One shared catalog fixture replaces the duplicate multilingual intent and number-word corpora. Both former datasets match the original values and ordering across 129 entries and create independent results. Behavior passed 155 cases, with one existing skip. |
| T011 | `CM-2d2d02befd315d53`, `CM-954c6ff7881d1ac1`, `CM-7810071f0e928652` | Live transcription request parameters fall from 8 to 5. Command vocabulary traversal and wake-word lead-ins reduce nesting while retaining separate resource validation. All 202 Deepgram tests passed. |

The count falls from 508 to 503, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 56,075 of 236,329 (23.73%) to 55,915
of 236,279 (23.66%). Clone groups fall from 4,343 to 4,307. In the comparison
base, the largest removed cross-fixture clone begins at
`FormsCatalogIntentTestCatalog.cs:65` and
`SpeechAssistantCatalogIntentHints.cs:25` and spans 817 tokens.

### Tenth follow-up batch

The comparison base is `51e34f3a69e80ea3088559f2713c9a9ab8a30dfa`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-20377e2df32277ce`, `CM-ef64ac2685749004` | The microphone lifetime owns admission, stop and shutdown coordination. The lifecycle keeps the session transitions and existing semaphore. Instance fields drop from 12 to 6 and maintainability index rises from 12 to 24. |
| T010 | `CM-6441cc425fbc93cd`, `CM-b51e60fea8f53792`, `CM-f9bbdd174621c9d2`, `CM-42156d42cb3f4197` | A scoped feedback flow owns field recognition, parse and validation failures. Field application coupling drops from 46 to 34. Constructor arguments and fields fall from 9 to 6. All 4,908 Dialogs tests passed. |
| T010 | `CM-1285d28cc890bee6`, `CM-596a36c1be056c92`, `CM-67fcfb023934d40b`, `CM-d0832586bc1dc4e5` | Wake listener tests group behavior around shared capture, coordinator and outcome setup. One xUnit collection keeps the cases serial. The syntax comparison retained all 29 declarations, attributes and arguments. All 2,161 Speech Runtime tests passed. |
| T011 | `CM-9b35510fb1c01943`, `CM-521303f9b273ea6a` | Selection name validation groups diagnostic metadata and receives 7 instead of 9 arguments. Schema reference resolution shares the external root and fragment parse path, reducing nesting from 5 to 4. All 634 MDA Contracts and 160 Schema Engine tests passed. |

The count falls from 503 to 491, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 55,915 of 236,279 (23.66%) to 55,536
of 236,086 (23.52%). Clone groups fall from 4,307 to 4,285.

### Eleventh follow-up batch

The comparison base is `cf56b8d88adacfe195ffad3b3ce214318aeef94c`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-95a6ff92e3bc9f42`, `CM-f00a37ec3ce9c7f8`, `CM-bbe073c8d6baa650`, `DUP-PRIVACY-SPELLING-SETUP` | The spelling privacy cases share their capture and form scenario setup with explicit choices for sensitive and ordinary feedback. The original 6 test declarations and 15 theory rows are retained. Type lines fall from 872 to 231, coupling from 160 to 28 and maintainability index rises from 2 to 22. |
| T010 | `CM-5c0ced612d546aca` | Active capture uses its existing trace for speech onset and barge-in diagnostics. The graph factory takes 7 instead of 8 parameters. All 2,161 Speech Runtime tests passed. |
| T010 | `DUP-INMEMORY-LANGUAGE-WORKFLOW` | Behavior and Voice App tests use one internal in-memory language workflow. It retains the marker write and settings update order. Behavior passed 155 tests with one existing skip, and all 347 Voice App tests passed. |
| T011 | `CM-1f1ac96c94996946` | The gRPC transcript writer uses the validated MIME and language pair and takes 7 instead of 8 parameters. The existing empty-transcript test checks the diagnostic fields. All 147 Service tests passed. |
| T010 | `DEP-BUNIT-ANGLESHARP` | A restore of the test projects reported [GHSA-pgww-w46g-26qg](https://github.com/advisories/GHSA-pgww-w46g-26qg) for AngleSharp 1.4.0. Update the three bUnit references to [2.15.2](https://www.nuget.org/packages/bunit/2.15.2). NuGet resolves AngleSharp 1.10.1 and reports zero vulnerable packages in each audited test project. All 4,908 Dialogs tests passed in addition to the Speech Runtime and Voice App suites. |

The count falls from 491 to 486, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 55,536 of 236,086 (23.52%) to 54,962
of 235,942 (23.29%). Clone groups fall from 4,285 to 4,262. The 522-token
privacy setup clone in `SpellingSecretFieldPrivacyEndToEndTests.cs` and the
478-token clone across the two `InMemoryUserLanguageSettingsWorkflow.cs`
copies were removed.

### Twelfth follow-up batch

The comparison base is `d8393e6684c03ae8c0f5d5086171ee4fcd000532`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-8b05715f60f28cc3`, `CM-3c2b8b36451aed71`, `CM-79d2cd130a296be0`, `CM-409e0d0cadf95246` | Session startup, restored acceptance and terminal commit have a lifecycle owner. The surface publisher handles terminal publication and closure. The runner drops from 9 to 5 constructor parameters and from 10 to 5 instance fields. All 4,908 Dialogs tests passed. |
| T010 | `DUP-FORM-DIALOG-TERMINAL-TELEMETRY` | Shared-variable and single-field repair scenarios reuse common strict telemetry setup. Each retains its dispatch IDs and ambiguity matchers. The 506-token clone is gone, and all 64 test declarations, parameters and attributes match. All 2,161 Speech Runtime tests passed. |

The count falls from 486 to 482, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 54,962 of 235,942 (23.29%) to 54,881
of 235,918 (23.26%). Clone groups fall from 4,262 to 4,260.

### Thirteenth follow-up batch

The comparison base is `5496a3f3cdb35af3952d531cf959148234793b87`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-0c7a98ecb0d893e2`, `CM-6ff3cf7b0f3ac00f`, `CM-38e820a75f417e56` | Active capture shares its scoped graph and accepts the existing typed attempt settings after admission. The internal coordinator takes 2 instead of 9 constructor arguments and the admitted call takes 3 instead of 8. The coordinator retains shutdown ownership. |
| T010 | `CM-1dca02e4596e1e1d`, `CM-ff26beb6afe7da02`, `CM-a76b0ecbe352b837` | Both internal gRPC send overloads take 4 rather than 8 arguments. The redundant forwarding method is removed. The first-chunk test exercises both send overloads with an additional theory row. All 2,162 Speech Runtime tests passed. |
| T010 | `CM-2b7f1619175b6314`, `CM-a1b2e2be188ceb3a`, `CM-6ca53bef24bd217f`, `CM-4527c39c212b0a15` | Status prompts share their template input, and the projection builder uses the existing form definition state and scope resolver with 2 rather than 8 constructor arguments. |
| T010 | `DUP-AMBIGUITY-TEST-FIXTURE`, `DUP-LANGUAGE-SWITCH-TEST-FIXTURE` | Common ambiguity scenarios reuse consistent test context, removing the 427- and 425-token clones. English and Italian switching reuse ordered setup and keep their separate prompt and state assertions, removing a 436-token clone. All 4,908 Dialogs tests passed. Behavior passed 155 tests with one existing skip. |
| T011 | `CM-a93616ac3d19f549` | The internal transcription orchestrator receives 3 instead of 8 arguments. The public service and provider entry points remain callable. Provider routing tests assert effective language, profile and options. All 54 Service Core and 202 Deepgram tests passed. |

The count falls from 482 to 471, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 54,881 of 235,918 (23.26%) to 54,398
of 235,624 (23.09%). Clone groups fall from 4,260 to 4,240.

### Fourteenth follow-up batch

The comparison base is `393e99f36820481d3c95134fd5e2e5b7649f8e2c`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-249c9522ec430923`, `CM-9dc4131c3f22712d`, `CM-d19cd366e161b4cc`, `CM-e3f759db44cd265e` | The spelling workflow takes the existing field-turn context. Its scoped strategy factory creates a fresh buffer and privacy-aware readback per attempt. Constructor arguments and fields fall from 9 to 4, and capture parameters from 11 to 4. All 2,162 Speech Runtime and 4,908 Dialogs tests passed. |
| T011 | `DUP-CHROME-COPY-TEXT` | Forms and Voice App compile one shared source file into their existing assemblies. The type stays internal and the five language values, case-sensitive selection and German fallback are preserved. Both former declarations had 12 duplicated code lines. The unfiltered scan reports zero duplicate type warnings. All 342 Forms and 347 Voice App tests passed. |

The count falls from 471 to 467, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 54,398 of 235,624 (23.09%) to 54,350
of 235,610 (23.07%). Clone groups fall from 4,240 to 4,239.

### Fifteenth follow-up batch

The comparison base is `12a3ec1b0fae0e80c36cde457c645fe02c84fc46`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-d1cf1c7f5535dffc`, `CM-31069d09ad3bef45`, `CM-3afda1963da8e86d` | Form selection receives its existing prompt runtime, with 4 rather than 9 constructor arguments. The catalog route and outcome handlers pass the existing turn selection, so both receive 7 instead of 8 arguments. All 4,908 Dialogs and 2,162 Speech Runtime cases passed. Behavior passed 155 cases with one existing skip. |
| T011 | `CM-966c92b8b96b5a7d`, `CM-2035cb5fa35107de`, `CM-9cda970ca731890c`, `CM-fdda8c516ad873f8` | The Forms HTTP fixture uses two explicit endpoint groups. Constructor parameters and fields fall from 14 to 2, replacing both long constructors. All 342 Forms tests passed. The harness confirmed 200 baseline comparisons for routing precedence, status and content, request cancellation, and response stream disposal. |
| T010 | `CI-MICROPHONE-DISPOSAL-TIMERS` | The disposal test pauses the recorder package clock while the app shutdown runs on its own timer. It checks the origin of the first timeout and confirms that retry waits for exactly one browser release. The [first hosted run](https://github.com/sprechen-io/sprechen-io/actions/runs/46411738352) timed out on retry, and the same failure was reproduced locally. The revised case passed six targeted runs and all 2,162 Speech Runtime cases. |

The count falls from 467 to 460, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 54,350 of 235,610 (23.07%) to 54,269
of 235,546 (23.04%). Clone groups fall from 4,239 to 4,230.

### Sixteenth follow-up batch

The comparison base is `ebc503e84fffcb5880c701c657cb5a35d247b6dc`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `DUP-FORM-DIALOG-MULTISELECT-FIXTURE` | Eight multiselect facts now have their own contracts and setup. The two test classes remain serial in one xUnit collection. The original fixture falls from 4,670 to 4,198 lines, from 264 to 238 for coupling, and from 64 to 56 public methods. Its four original findings stay open. All 2,162 Speech Runtime tests passed. |
| T011 | `CM-073135e114f8d40a`, `CM-ef39162b3c3c2e00`, `CM-3f7ab49b632c40c7` | The gRPC tests group transcript, validation and synthesis error scenarios. The shared assertions cover the same status, provider and telemetry behavior. All 147 Service tests passed. |
| T011 | `CM-1cc6491b7371f124`, `CM-5292666c65aa172f`, `CM-47cd3116aaf75231` | Catalog validation fixtures follow forms, catalog shape, selection options, and voice settings. Shared catalog builders and assertions retain the original invalid inputs and diagnostics. All 634 MDA Contracts tests passed. |

The count falls from 460 to 454, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 54,269 of 235,546 (23.04%) to 53,939
of 235,427 (22.91%). Clone groups fall from 4,230 to 4,199. A syntax comparison
confirmed all 110 test declarations, arguments and attributes.

### Seventeenth follow-up batch

The comparison base is `6b6050a8624c62a476f9d87c21052106dd981ede`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-e05dc97547e6ab33`, `CM-c9516ac70db707b2`, `CM-489e4b106a1f319f` | Set capture and announcements have one speech owner using the current field options and selection buffer. Strategy coupling drops from 45 to 30, constructor arguments from 7 to 6, and fields from 10 to 7. All 4,908 Dialogs tests passed. |
| T010 | `CM-50cc4460282e34ce`, `CM-0dc1b88b29450292`, `CM-a3af7a5907ee5b61`, `CM-4cd072190e4fe777` | Wake-word effect tests follow lexical activation, acoustic activation, setup, recovery and cancellation. The shared scenario helper takes 5 instead of 9 arguments. One xUnit collection keeps the cases serial. All 2,162 Speech Runtime tests passed. |
| T011 | `CM-455658c0bf5da2ed`, `CM-146de5b71b656a2e`, `CM-79a4d1a7a8c61800` | Reference field builder cases follow identifiers, localization, editability, input type and validation. The fixtures share an xUnit collection. All 342 Forms tests passed. |

The count falls from 454 to 444, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 53,939 of 235,427 (22.91%) to 53,696
of 235,379 (22.81%). Clone groups fall from 4,199 to 4,175. The declaration
comparison confirmed all 58 existing test cases with the same parameters and
data attributes.

### Eighteenth follow-up batch

The comparison base is `d61f46dacf12a8e900183d1ce9b1021fb5915e9f`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `DUP-FORM-DIALOG-CAPTURE-RECOVERY` | Nine capture recovery tests have their own fixture and reuse the single-field repair script and exact prompt checks. The original dialog fixture falls from 4,198 to 3,529 lines, from 238 to 224 for coupling and from 56 to 47 public methods. Its four original findings stay open. |
| T010 | `CM-64775661fe1f870b`, `CM-238b3d4d3041113e`, `CM-b0d34e1943fa0144`, `CM-f7ad0ccc97379707` | First PCM tests group timing, retry, playback timeout and consumer behavior. Each case uses fresh fixture state in one xUnit collection. All 2,162 Speech Runtime tests passed. |
| T010 | `CM-95f471df9231cdc9`, `CM-a4ade5a0a2320917`, `CM-8cf40cd7a3229c4f` | The status executor delegates to the existing CQRS handlers and dedicated status and summary queries. Constructor arguments fall from 8 to 6 and fields from 10 to 6. Status and readback use the same mutable form state and policies. |
| T010 | `CM-0a1d0390b30825b7`, `CM-8b65bf9622a6e683`, `CM-e3e2b5dba75ac524`, `CM-a549a5d83cae4104` | Additional-field proposal cases group eligibility, transactions, and prompt sequence. They retain approval, cancellation, and privacy assertions. All 4,908 Dialogs tests passed. Behavior passed 155 cases with one existing skip. |
| T011 | `CM-143214942ec0bfb8`, `CM-c16bb607a4af1739`, `CM-d65c4154567198f5` | Form contract preflight tests group graph, variable, constraint, reference and localization semantics with the same invalid inputs and diagnostics. |
| T011 | `CM-38e2966db4e641b8`, `CM-8bd87aa2e7de87d1` | Envelope schema tests group context, record, payload and event checks around shared data. All 634 MDA Contracts tests passed. |

The count falls from 444 to 428, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 53,696 of 235,379 (22.81%) to 53,044
of 235,145 (22.56%). Clone groups fall from 4,175 to 4,091. The declaration
comparison confirmed all 143 existing test declarations, parameters and attributes.

### Nineteenth follow-up batch

The comparison base is `9bc8a6c26bde16d956a0551e54166f2870f414ed`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-36daaeeb1280fbdb`, `CM-228c151bfa9a3332`, `CM-d277423c448f4f8e`, `CM-94a2d9c405c69641` | Each spelling attempt owns its speech and command turn. The strategy retains buffer and confidence updates and uses the existing block readback. Coupling drops from 46 to 25, constructor arguments from 9 to 6, and fields from 12 to 7. All 2,162 Speech Runtime and 4,908 Dialogs tests passed. |
| T010 | `CM-f57ce2c79e28df72`, `CM-71a803c5a92e6f47`, `CM-9c80cea2ca2e48aa`, `CM-14dc665f8a3e49c3` | Confirmation tests group captured values, privacy and consent, confirmation text, and rendering. They retain their 21 declarations and 50 theory rows and share one xUnit collection. |
| T010 | `DUP-FORM-DIALOG-TEXT-COMMAND-ROUTING` | Nine tests share text-command routing setup and keep the original form dialog collection. The original class drops from 3,529 to 3,115 lines and from 47 to 38 public methods. Its four inherited findings remain open. |
| T011 | `CM-f8a4aef593f051b2`, `CM-423dbb363696fcd3`, `CM-84bd18211c4a0f14` | The Forms test document builder uses the input contract's identifiers, versions, bindings, and localization. The four client cases retain request and response ordering, caching and failure checks. All 342 Forms tests passed. |
| T011 | `CM-7356e7c919e26aea`, `CM-82c264e93fcf34e8`, `CM-e8cb8bb5c8da7976`, `CM-c68d3720aea61397`, `CM-27abec2a0020870b` | Service gRPC tests group synthesis, transcription and conversation cases. Recognition endpoint setup has a focused factory. The 12 original service test bodies match after normalizing equivalent helper calls. All 147 Service tests passed. |

The count falls from 428 to 412, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 53,044 of 235,145 (22.56%) to 52,714
of 235,062 (22.43%). Clone groups fall from 4,091 to 4,070. The declaration
comparison confirms 102 existing test declarations, parameters and attributes.

### Twentieth follow-up batch

The comparison base is `4c663c10a79ea1dd7a2c289fa4c8537b2252d362`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-7bbc52c916844a8f`, `CM-b543c5b07aac55e8`, `CM-a1e2ffd38d0be0a4` | The scoped field-value router keeps date, digits, spelling, set entry, and ambiguity handling in their original precedence after command preemption. Orchestrator arguments and fields drop from 9 to 5. Transcript tests reuse their strict capture and focused-turn setup. |
| T010 | `CM-87a94d9eb9e545f4`, `CM-cddd13c538ee40c7`, `CM-7387a8258e16a4bc`, `CM-f06dad67b05d69c2` | Digits and set capture take the existing field-turn context and create a fresh strategy and buffer each time. All three accumulation workflows share field-turn projection. Constructor arguments drop from 7 to 3 and capture arguments from 10 to 4 for digits and set entry. |
| T010 | `CM-020b499c0186279d`, `CM-883bef6496361b54`, `CM-395966c0d217512d` | Scoped wake retry logic owns pacing and availability guidance. Each listening run retains separate capture and transcription counters, with the original delay and cancellation ordering. Coordinator arguments and fields drop from 9 to 6. |
| T010 | `CM-295c77d3dfbf0dc9`, `CM-6e0573f1b7e487a3`, `CM-3f370ecd795cf633`, `CM-dc572444add49c54` | Reducer fixtures group wake, return and language, application selection, voice pause, silent editing, submission, and unsupported transitions. All 40 test method declarations and the theory data provider were preserved. One xUnit collection keeps the cases serial. |

The count falls from 412 to 398, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 52,714 of 235,062 (22.43%) to 52,420
of 234,878 (22.32%). Clone groups fall from 4,070 to 4,051. The declaration
comparison confirms 193 existing test declarations, parameters and attributes.
All 2,162 Speech Runtime and 4,908 Dialogs tests passed. Behavior passed 155
cases with one existing skip.

The full-tree measurement uses the released analyzer's platform-reference
mode, so its coupling analysis includes unresolved external types. The source
comparison keeps the same scope and limits. The .NET projects are compiled
and tested separately with their actual dependencies.

### Twenty-first follow-up batch

The comparison base is `83c8a06fbc98ceaf38a900e1542d91d1980efcb4`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `DUP-CAPTURE-SLOT-COMPLETION` | Both internal capture slots share per-slot completion, segmenter access and cancellation registration. The 166-token clone is gone. Typed callbacks, mode-specific behavior and existing teardown ordering stay with their owners. All 2,162 Speech Runtime tests passed. |
| T010 | `DUP-WORKFLOW-COMMAND-CATALOGS` | Digits and spelling use the same catalog loader and matcher while keeping separate lazy catalogs and public entry points. The common form catalog uses the identical loader. The 208-, 128-, and 73-token clones are gone. All 5,216 baseline output comparisons matched. |
| T010 | `DUP-FORM-DIALOG-CONSTRAINT-VALIDATION` | Thirteen cases now group retry, accepted values, numeric parsing, and cross-field validation. Two numeric cases share exact range data. The original fixture falls from 38 to 25 public methods and retains its remaining four findings. All tests remain in the same serial collection. |
| T010 | `CM-a5fabee477053999`, `CM-b459e3046c103aae`, `CM-70de283467b9dbb5`, `CM-251b0a1b544a8554` | Outbox fixtures group delivery, checkpoint validation, identity, logging, ownership, recovery, terminal validation and transition adoption. The original 41 methods, data and assertions were retained. All 4,908 Dialogs tests passed. |
| T010 | `TEST-OUTBOX-UNKNOWN-CORRUPTION` | All four moved switch statements reject unknown mutation names explicitly. All original theory data and assertions remain valid. The full Dialogs suite passed again. |
| T011 | `CM-1a183a72671652cf`, `CM-e1fa9001eed286d8`, `CM-93efc8be178e8389`, `CM-940009d429e23ede` | Voice App fixtures group settings interactions and overrides, announcements, diagnostics, study identity, and disposal. All 347 Voice App tests passed. |
| T011 | `CM-3febd5a2b19c938d`, `CM-ac22e550c852bb7a`, `CM-7a751bf8393213a2` | Schema tests organize references, array, object, string and number validation and reuse three exact input pairs. All 160 Schema Engine tests passed. |

The count falls from 398 to 387, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 52,420 of 234,878 (22.32%) to 52,002
of 234,878 (22.14%). Clone groups fall from 4,051 to 4,042. The declaration
comparison confirms 165 existing test declarations, parameters and attributes.

### Twenty-second follow-up batch

The comparison base is `8e6e4bbe0a2f2add36027df662dd16ccfb5abe69`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `DUP-FIELD-INTERACTION-ENTRY-GUIDANCE` | Shared group guidance, capture and submission setup preserves the original strict mocks and all 46 test declarations and 65 case rows. The date, time, multiselect, spelling and choice guidance fixtures remain in one serial collection. The original class drops from 2,960 to 1,344 lines, from 142 to 81 for coupling, and from 46 to 16 public methods. Its four inherited findings remain open. |
| T010 | `CM-23d7696c85afa1ec`, `CM-529ffe5270030b1d` | The streaming session keeps shared stop and disposal tasks. Its resource owner manages the audio source, duplex call and loops, and linked cancellation. Request metadata groups language and correlation. Constructor arguments drop from 7 to 6 and fields from 11 to 5. All 2,162 Speech Runtime tests passed. |
| T010 | `CM-7dfb8c2418991b09`, `CM-e6db639b536b312d` | Session entry handles language choice, study binding and onboarding. The assistant service continues to own the host, input and known state. Coupling drops from 51 to 33 and fields from 9 to 6. All 4,908 Dialogs tests passed. Behavior passed 155 cases with one existing skip. |
| T011 | `CM-2d6ecb1f4f6ca3f2`, `CM-d5803b792843edfe` | The envelope reader owns bounded ingestion and admission validation. The partition writer owns strict JSONL validation and archive entry data. Acceptance constructor arguments drop from 7 to 6 and archive builder coupling from 42 to 34. All 342 Forms and 24 JSONL Store tests passed. |

The count falls from 387 to 381, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 52,002 of 234,878 (22.14%) to 51,298
of 234,459 (21.88%). Clone groups fall from 4,042 to 4,020. The declaration
comparison confirms 54 existing test declarations, parameters and attributes.

### Twenty-third follow-up batch

The comparison base is `ea7ecf13ff6543c2432097f5c1caed60ef8ad84f`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-be0e09f09f69112e`, `CM-cd79f683c91ff38b`, `CM-16142d823104d29c`, `CM-571397868e493620` | The 18 field transcript declarations group capture, permission and keyboard input, literal mode, parsed commands, and ambiguity. All theory data and 87 assertion and verification calls matched. |
| T010 | `CM-7819282d6720e1f5`, `CM-ac7b8568bc8417ce`, `CM-274b8d829a2f922e`, `CM-9d6530e9065644df` | Nine event-family fixtures preserve the 54 telemetry declarations and 10 theory data rows, with the same payload, emission and privacy assertions. |
| T010 | `CM-e09b5b2affbbc84f`, `CM-8ca7728db4364440`, `CM-732c40c4e8b22236`, `CM-0bb8e468ddc9c6e6`, `DUP-FORM-RUNTIME-CONDITIONAL-VALIDATION` | Form runtime tests group editing, navigation, privacy and conditional validation. Shared contract setup removes the 368-token clone. The original 27 declarations across both fixtures and all 10 serialized contract snapshots match. |
| T010 | `DUP-FORM-DISCOVERY-FIXTURE` | The projection and voice handler tests share a factory for fresh instances of the same discovery contract. The 402-token clone is gone, and all three original case bodies match. All 4,908 Dialogs tests passed. |
| T010 | `DUP-FORM-DIALOG-PRIVACY-SCENARIOS` | Six voice-access and readback scenarios use a focused fixture and keep one serial collection with the existing dialog cases. Both telemetry and structured-log privacy assertions and all 25 declarations match. All 2,162 Speech Runtime tests passed. |
| T011 | `CM-692ae4fc2c41c9cf`, `CM-54db92d3f08d6954`, `CM-2e2483898b0a730d`, `CM-6d63e342442d6af8` | Page and navigation fixtures group routing, loading, language, study links, progress and validation with the same cases. All 342 Forms tests passed. |

The count falls from 381 to 365, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 51,298 of 234,459 (21.88%) to 50,380
of 233,947 (21.53%). Clone groups fall from 4,020 to 3,933. The declaration
comparison confirms 179 existing test declarations, parameters and attributes.

### Twenty-fourth follow-up batch

The comparison base is `8fb00cd4924f95b96a2a4bb3fc66b4fb735f8685`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-b86c08a0736ceb86`, `CM-bebf040dec45f0cf`, `CM-866ae71cbd4cf68e`, `CM-1f261f316fea7d11` | The remaining field interaction tests group guidance, command routing, input availability, readback and confirmation. All 16 declarations, 18 cases and 50 assertion and verification calls were preserved. The original class and the extracted fixtures meet the measured limits. |
| T010 | `DUP-FIELD-JUMP-SCAN` | Field name and label resolution reuse one ordered scan with separate selectors. The resolver still checks spoken names across all fields before inspecting labels. A regression case covers an earlier label collision with a later audible-only spoken name and checks that focus stays put. All 4,909 Dialogs tests passed. |
| T011 | `CM-36d4d8ebf8338523`, `CM-b85bb4f4725bb8f6`, `CM-f6c98b813d1804fe` | Voice layout and copy tests group drawer, offline, prerendering and localization behavior. The fixed-location navigation double retains all four callers. All 347 Voice App tests passed. |
| T011 | `DUP-DIAGNOSTICS-REQUEST-FLOW` | Four routes share JSON parsing, field projection and response lifecycle. Their ordered allowlists, log categories, payload errors and endpoint metadata stay with each route. All 93 Web HostSupport and 12 existing field-coverage cases passed. |
| T011 | `DUP-DEEPGRAM-KEYTERM-LANGUAGE-MAP` | Command and confirmation vocabularies share language map normalization and ordered lookup. Their separate resource readers, normalized-key collisions and first occurrence order retain their behavior. All 202 Deepgram tests passed. |
| T011 | `DUP-LANGUAGE-CODE-NORMALIZATION` | Service, Speech and FormSurfaces compile the same normalization function. Both public record types and the FormSurfaces failure value are preserved. Parity matched for 422 inputs in two cultures and for public API shape and default values. The 85-token overlap is gone and the 208-token record clone drops to 143 tokens. All 54 Service Core, 129 Contracts and 2,162 Speech Runtime tests passed. |

The count falls from 365 to 358, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 50,380 of 233,947 (21.53%) to 49,690
of 233,683 (21.26%). Clone groups fall from 3,933 to 3,869. The declaration
comparison confirms 46 existing declarations and one new regression case.

### Twenty-fifth follow-up batch

The comparison base is `ae279d4964530261e33322ea805c62aa38927bbc`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-427e434a1353886f`, `CM-8167256f5cfdccce`, `CM-30f711aefe8ba3b4`, `CM-047db26c09ecc5d2`, `CM-bb0f6aae9bb160b2` | Capture, replay, silent field telemetry, and field error fixtures reuse their common form setup. Feedback and recovery keep their original strict calls and cases. All 4,909 Dialogs tests passed. |
| T010 | `CM-a9b143747f9eab92` | Nine tests group spelling, literal input, digits and keyboard handoff in the original serial collection. The original fixture now has ten public test methods. Its coupling, maintainability and size findings remain open. |
| T010 | `CM-cecad0502f1ad19b` | Playback subscription and gate transitions have dedicated owners. The same lock controls desired versions and browser acknowledgments. Fields drop from 13 to 8. One regression checks both unsubscribes and observer recreation. All 2,163 Speech Runtime tests passed. |
| T010 | `DUP-ACCUMULATION-CAPTURE-RESULT` | Set and spelling capture reuse outcome classification. Their individual capture modes, readback and confidence updates keep their order. All 75 focused cases passed before and after. |
| T011 | `CM-12fc395fb534d153`, `CM-dba9b05d0fb3b571` | Telemetry schema assembly and validation have focused owners, and ledger tests group canonical lines, envelope validation, and receipt time. All three generated TypeScript files match the tracked bytes. The checkpoint file retains SHA-256 `5c412bf1d3eb8e32ae1dc102b7d674e7958a1c01f45d8742ee59992b3a327759`. All 342 Forms and 24 JSONL Store tests passed. |
| T011 | `SCHEMA-REGEX-TIMEOUT` | The literal validator constructs regexes with a one-second match timeout and the original regex options. All 342 Forms tests passed again, and the generator reproduced the tracked files byte for byte. |
| T011 | `TEST-TELEMETRY-GENERATOR-COVERAGE` | The Forms suite runs the checkpoint schema generator against the source documents and compares its UTF-8 output with the tracked file. Local Cobertura covers all five lines lost in the previous hosted comparison. All 343 Forms tests passed. |
| T011 | `CM-86dab4334da9351e`, `CM-e148b6f5f871f43b`, `CM-3a56860606c06c16`, `CM-cb89ff4a420db3e8` | MDA tests group sensitive policy defaults and validation, localization, and voice settings. All original declarations, data, and assertion bodies matched. All 634 MDA Contracts tests passed. |

The count falls from 358 to 345, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 49,690 of 233,683 (21.26%) to 49,271
of 233,617 (21.09%). Clone groups fall from 3,869 to 3,826. The declaration
comparison confirms 111 existing test declarations and two new regression cases.

### Twenty-sixth follow-up batch

The comparison base is `d5ad1f101851b3e2c1df8261e83e6ce480cea433`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-84bdde5ebafc9fdf`, `DUP-WAKE-SETUP-AND-STITCHING` | Wake tests share common enrollment and utterance cycle setup. The original timings, transcript order, and expected audio and activation outcomes are preserved. The stitching fixture has an accessible constructor within its file-local type. All 2,163 Speech Runtime tests passed after that correction. |
| T010 | `CM-82dc2d247bb5188e`, `CM-8aeedc976142ddac`, `CM-f57c7e92bc0ea77a` | Transcript parser fixtures group numeric, spelling, locale, choice, and normalization behavior. All 80 declarations and 145 theory data rows matched. All 4,909 Dialogs tests passed. |
| T010 | `DUP-SELECTION-PROMPT-RELISTEN` | The two selection builders use the existing catalog composer for the common re-listen composition with separate modeled IDs. All 111 focused cases passed before and after, and 32 snapshots matched. The 145-token clone shrank to 133 tokens. |
| T011 | `CM-2cd8d4784d33c7a8`, `CM-8424aff767b8ec45`, `CM-f9a0d4d2e4dc5366`, `CM-04817611b766ec21` | Preflight fixtures group binding, privacy, input mode and validator behavior. All 44 declarations and 16 theory rows matched with the same contract data and diagnostic order. All 634 MDA Contracts tests passed. |
| T011 | `CM-6ab7b6c0b79aea7e`, `CM-de6bc188f142e252`, `CM-a525d59302eb98c2`, `CM-379e989fefcb66d0` | Proxy cases group request, response and error behavior. Voice resource tests separate localization and alignment. All 93 Web HostSupport and 11 Voice tests passed. |

The count falls from 345 to 333, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 49,271 of 233,617 (21.09%) to 48,857
of 233,472 (20.93%). Clone groups fall from 3,826 to 3,806. The declaration
comparison confirms 156 existing test declarations, parameters, and attributes.

### Twenty-seventh follow-up batch

The comparison base is `a7bbf3897dde21602d0e6989c5a435d88f08830b`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-8de56e08ca083504`, `CM-29bdb6ed00a30dd8`, `CM-3b34d806d6651ee9` | The ten remaining dialog scenarios use focused terminal, navigation and feedback fixtures. Dialog composition, contract construction and telemetry have dedicated test owners. Strict telemetry, capture and existing serial tests remain covered. All 2,163 Speech Runtime tests passed. |
| T010 | `CM-f1c752217f50c3fc`, `CM-235a5de10999daad`, `CM-98632c6702de014c` | Constraint validator tests follow input types, bounds, membership, pattern and cross-field rules. All 83 declarations, 13 theory data rows and 23 setup methods matched. |
| T010 | `CM-809ac46bd0368d63`, `CM-4718009fe6c9be3c`, `CM-5ef657f87af506b1` | Rule engine tests group condition evaluation, actions and state transitions. All 70 declarations and bodies matched in one serial collection. |
| T010 | `CM-91e48708350a1abe`, `CM-30999227927ca646`, `CM-25179fd3c66950ef` | Global command parser fixtures preserve aliases, modeled data, order, and command and navigation behavior. All 54 declarations, 30 theory rows and 138 assertion calls matched. All 4,909 Dialogs tests passed. |
| T011 | `CM-e734026a416e918f`, `CM-89259e1601368816` | Forms page registrations have an index-page owner with the same descriptors, lifetimes, and order. gRPC start derives core MIME from the retained wire value, taking six rather than seven constructor arguments. All 343 Forms and 147 Service tests passed. |
| T011 | `CM-0b9c231e959d77b1`, `CM-5ab3f116831e8152` | Live and prerecorded Deepgram tests group request formatting, server terms and request terms with the same defaults and 158 ordered assertions. All 202 Deepgram tests passed. |

The count falls from 333 to 317, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 48,857 of 233,472 (20.93%) to 48,746
of 233,630 (20.86%). Clone groups fall from 3,806 to 3,805. The declaration
comparison confirms 314 existing test declarations, parameters, and attributes.

### Twenty-eighth follow-up batch

The comparison base is `abd7f809837af0e8d9d71648eb1bfd658eec9746`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-5a4c2f6319dc0ee5` | Separate the continuous listening session from capture admission and shutdown. Preserve microphone acquisition, dispatcher registration, capture interruption and disposal under the existing bounded waits. All 2,163 Speech Runtime tests passed. |
| T010 | `CM-46ca7e87ce0a437f`, `CM-8b275c9eccbf06fd`, `CM-cd23a385b6664a8a`, `CM-e2b34c1bd075c15c` | The form speech fixtures group transcript, no-input, failure, playback and telemetry cases in one serial collection, retaining the original tests and 85 assertions and mock verifications. |
| T010 | `CM-ba2c064729a17a78`, `CM-0a048f6c5d485065`, `CM-b98950d4f940796e`, `CM-d51df076cf73695a`, `CM-57382bad7c606910` | Give capture, playback and wake configuration responsible owners. Map the session-entry language offer through its own dependency type. The session-entry coupling falls from 41 to 38, and the two test context fixtures improve from 65 to 63 and 56 to 54. All 155 Behavior tests passed with one existing skip. |
| T010 | `CM-64dde3c356a995e4`, `CM-7462cac14d585f29` | Centralize interpreter initialization and its CQRS ownership. The former seven-argument call sites use the existing factory and the loop-guard fixture stays at the same coupling. All 4,909 Dialogs tests passed. |
| T010 | `CM-e6e2c649097c099a`, `CM-2c6316eedaa805a8`, `CM-30dbbdf2b6cf253f`, `CM-f58a3424b4f3f68f`, `CM-c69ae8169419954b`, `CM-a9e005dd4ddd4a42` | Give field-turn tests the production capture request or a scenario with its own error-handling setup. All 99 focused cases pass with the same declarations and theory data. |
| T010 | `CM-7f197acd7117bf0c`, `CM-908f6c8cbe7ff027`, `CM-1dd1e6fc70fa76e9`, `CM-65913a135fb361aa`, `DUP-SELECTION-CATALOG-PROMPT-FIXTURE` | Form and catalog prompt cases share a model fixture and group matching behavior while preserving data and serial execution. All 68 cases retain their bodies and declarations. The largest cross-suite match falls from 327 to 263 tokens. |
| T010 | `CM-83eff5fadae185c8`, `DUP-TWO-GROUP-FORM-CONTRACTS`, `DUP-CONTROLLED-AUDIO-TEST-SOURCE` | Name the fixed test navigation for its role. Build two-group form contracts using the same structural template and preserve byte-identical serialized contracts, distinct constraints and fresh object graphs. The largest matching fragment falls from 349 to 74 tokens. The 303-token audio double clone disappears because both test projects compile the same source. All 347 Voice App tests passed. |

The count falls from 317 to 294, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 48,746 of 233,630 (20.86%) to 48,178
of 233,399 (20.64%). Clone groups fall from 3,805 to 3,770. The declaration
comparison confirms 125 existing test declarations, parameters and attributes.

### Twenty-ninth follow-up batch

The comparison base is `3177e5104b437f38da44790fbd1036db6b6c7715`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-39bc31c57b6e74a8`, `CM-06d37367a0404f0a`, `CM-89ea88ba3faed62b`, `CM-7ad2e9e8466c2d86` | Service scenarios share the matching setup and retain 11 declarations and all 16 cases in one serial collection. |
| T010 | `CM-83a7086b81b6d708`, `CM-5fbad175cc6134fa`, `CM-35e9ed4db2edfcd0` | PCM segment fixtures follow speech onset, recovery and completion behavior. All 24 original declaration and test bodies match. |
| T010 | `CM-dd93242c9e1f5607`, `CM-e433ea9cc94f0188`, `CM-387265e089985e3a`, `DUP-CATALOG-LANGUAGE-AND-FEEDBACK-SETUP` | Selection setup shares the catalog and queued input owner. Preserve ordered bilingual prompts and separate language-command and feedback assertions across eight cases. The original 330-token setup match is gone. |
| T010 | `CM-2e302ee0beb98323`, `CM-8fc134f0547adcfc`, `CM-12893bd8114c6898`, `CM-96e754c63b77bbfe` | Group 14 transcript-branch cases under their behavior owners and keep 64 original assertions and verifications. |
| T010 | `CM-409487fdbe88b97c`, `CM-2250660a25daa345`, `CM-4d1b2bf72588f2b9` | Separate audio observations from attempt identity and capture timing. Distinguish frame analysis, buffering and the capture shutdown fence while preserving timeouts and microphone reacquisition. In the focused scope all 371 cases passed. |
| T010 | `CM-c1d75043048f577f`, `CM-abdcf50b3eed2ea2`, `CM-4b2c0cf705a87a2e`, `CM-57c5745ab8864145` | The gRPC factory consumes start metadata once. The language confirmation transport owns its duplex teardown and the session admits stop and disposal once. TTS retries consume the actual linked cancellation signal and wire status. All 97 focused cases passed. One retry-policy check covers the shared signal. Three runner cases still exercise caller cancellation, playback supersession and barge-in separately. |
| T010 | `CM-4d22701ec104c99b`, `CM-702e664df62d67a2`, `CM-a2d405f6a379f0b1`, `DUP-ASSISTANT-WORKFLOW-SETUP` | Group eight workflow tests with common setup in one serial collection. The 32 assertions and verifications match. The longest setup match falls from 311 to 160 tokens. |
| T010 | `TEST-TTS-PLAYBACK-COOLDOWN` | Check the 50 ms playback cooldown using the existing fake time provider. The state uses the system clock by default. The test asserts the inclusive boundary and expiration one tick later. |

The count falls from 294 to 270, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 48,178 of 233,399 (20.64%) to 47,091
of 232,965 (20.21%). Clone groups fall from 3,770 to 3,701. The declaration
comparison confirms 89 unchanged test declarations. One stream test also
checks caller wait cancellation and shared disposal. The retry policy covers
its combined input, while the existing runner cases verify all three sources
individually. The 2,161 Speech Runtime, 4,909 Dialogs, 155 Behavior and 347
Voice App tests pass. One existing Behavior test remains skipped.

### Thirtieth follow-up batch

The comparison base is `a738ee536056fce7ceacb566ab57960ac47484bb`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `DUP-OPTIONAL-BROWSER-INTEROP`, `DUP-TELEMETRY-PROJECTION-PAYLOAD` | The three browser services share the same optional invocation policy with preserved identifiers, arguments and fallbacks. Ingestion and checkpoint validation share JSON conversion for canonical transition projection. The 130- and 131-token matches are gone. Two payload tests cover scalar conversion, property case, replacement order and preserved JSON element lifetimes. |
| T010 | `CM-5af15d3d283599ca`, `DUP-SET-CONSTRAINT-READING` | The equality and one-of evaluators use the same JSON set reader. All 12 one-of test declarations and existing behavior remain covered. The 121-token match is gone. |
| T010 | `CM-4279322a31169c15`, `DUP-ADDITIONAL-FIELD-PROPOSAL-MODEL` | Preparation and lifecycle tests share the base proposal form while retaining separate editability, privacy and rule settings. All 15 declarations and bodies match. All 74 serialized contract comparisons matched byte for byte and covered independent snapshots. The 308-token match is gone. |
| T010 | `CM-96b659524e5ca113`, `CM-3c00cb5f5f212de4`, `CM-2caea8a9fb6ae6ee`, `CM-eaec7686f55c3aac` | Read-only navigation tests group jump, input, and field group behaviors. All 16 declarations retain their inputs, including the restricted readback example. The shared setup match with the adjacent interaction fixture falls from 285 to 59 tokens. |
| T010 | `CM-7f5aeae40e480c09`, `CM-a3b35087e03b4875`, `CM-df555482fdce5ee9`, `CM-bc736f8ab37f9e08`, `CM-7c153417e06cf5c4` | All 29 set tests remain in one serial collection. The capture branch uses the shared set capture fixture and keeps branch-specific assertions. All 42 focused cases passed, and the 283-token match is gone. |
| T010 | `CM-3f142f50bbcba6c3`, `CM-d1acc9f2e3201887`, `CM-91914ffd7d0d9941`, `CM-968ab1709a76dad7` | The spelling scenarios cover discovery, confidence, terminators and capture feedback with the same 22 declarations, five theory rows and 40 assertions. The scenario helper has five arguments. |
| T010 | `CM-38de06574dc73c75`, `CM-ad39a1fb478635e5`, `CM-496c887b86288a09`, `CM-431a6c50f2365c53` | Catalog utterance theories reuse ordered command and language sources. All 870 rows matched byte for byte and passed before and after. |

The count falls from 270 to 251, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 47,091 of 232,965 (20.21%) to 46,319
of 232,578 (19.92%). Clone groups fall from 3,701 to 3,650. The declaration
comparison confirms 104 original declarations and two new payload tests.
All 636 MDA Contracts, 24 telemetry store, 343 Forms, 2,161 Speech Runtime,
4,909 Dialogs and 155 Behavior tests passed. One existing Behavior test
remains skipped.

### Thirty-first follow-up batch

The comparison base is `dd9df58a7868818d99d8a9d48f3557ad293bf4bf`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-d2698ce02b47e4db`, `CM-3540ba26cb4f9b93`, `DUP-TEST-MESSAGE-BUS-SIGNALS` | Test message buses expose their per-instance signal adapter. Callers use the same signals and separate transports. The 281-token forwarding match is gone. |
| T010 | `DUP-SELECTION-PROMPT-FORWARDING` | Form and app selection call the existing typed prompt owners with their original model IDs. The 133-token builder match is gone. All 44 serialized catalog IDs match. The language-repeat test checks its modeled text and the help fixture uses the matching prompt ID. |
| T010 | `CM-593760c159a09634`, `CM-d5612416fe415ec9`, `CM-dcaaa151b6e49602` | All 59 value parser declarations retain their arguments and test bodies in one serial collection grouped by value behavior. |
| T010 | `CM-25d7038225625fdb`, `CM-857cbcead6fa9f97`, `CM-124516fa8598d97c`, `CM-996da039ec7efe7e`, `CM-2987598770197036`, `CM-b12a88b36553ba53` | Candidate matching and confirmation transition tests preserve 37 and 22 declarations in two separate serial collections. All 136 scoped cases passed. |
| T010 | `TEST-STEADY-CHUNK-ALLOCATION` | The allocation test measures repeated warm runs on one thread per sample under the original bound. After one intermittent run, four focused and two full suites passed for each source. A temporary allocation in each test consumer made the new check fail with 528,000 bytes. The probe was removed. |

The count falls from 251 to 240, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 46,319 of 232,578 (19.92%) to 46,071
of 232,360 (19.83%). Clone groups fall from 3,650 to 3,646. The declaration
comparison confirms 258 existing declarations, parameters and attributes.
All 2,161 Speech Runtime, 4,909 Dialogs, 155 Behavior and 347 Voice App tests
passed. One existing Behavior test remains skipped.

### Thirty-second follow-up batch

The comparison base is `e33c16508d7ea92d663e88deef024524f21e4b2a`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-2758be7d59bdf947`, `CM-5bac41a5ab328d5f` | Both internal input-feedback resolvers take a shared cue and retain the public facade. Their method counts fall from 16 to three. Facade metadata and 7,731 results or exceptions matched byte for byte. All 226 scoped cases passed. |
| T010 | `CM-594a4aa8aa339513`, `CM-b85f16513bd34d75`, `CM-43f1a3979fa8b059` | Character termination and field submission routing delegate their existing decisions to focused owners. Each original method goes from nesting depth five to two. All 12 workflow declarations and bodies match in one serial collection. |
| T010 | `CM-84b8081f9884b1c1` | The run operation owns the reducer and effect context. Immediate constructor validation and exact context forwarding are covered. All 76 State tests passed, including one new null-reducer test. |
| T010 | `CM-fe1ef05b638d163c`, `CM-b7b2347ae3697e08`, `CM-9dcade1530872208`, `CM-da2b145131848fc2` | Browser registration has scoped owners. Eight descriptor sequences and scoped aliases match. Capture failure feedback has a dedicated publisher. All 15 capture-surface declarations and 32 scoped cases are retained. |
| T010 | `CM-7a414e88f317267d`, `CM-0174d4673e2fdf73`, `CM-9cf072277e209963` | All 44 prompt category declarations, bodies and 49 inline data rows match in one serial collection grouped by behavior. |
| T010 | `CM-c71ff02d26a45581`, `CM-62a2d6b512cf18c8`, `CM-89dc47e39053a8b4`, `CM-ed9d80a3427ac0bc` | Confirmed field completion tests group acknowledgment, progress, navigation and closing capture. All 11 declarations and cases are retained in one serial collection. |
| T010 | `DUP-MULTIFORM-SELECTION-SETUP`, `DUP-UNDECIDED-CONFIRMATION-SCENARIO` | The two real selection workflows share their specific setup, and the two undecided confirmation cases share their scenario while keeping distinct confidence and session values. Their largest matches fall from 296 to 192 and from 288 to 189 tokens, with all seven declarations and eleven cases preserved. |
| T010 | `TEST-FORM-AUTOMATIC-SUBMISSION-COVERAGE` | The coordinator test submits an already completed form. It verifies the real submit service applies rules before validation and submits once without a focused field. Cobertura records a hit on the extracted helper. |

The count falls from 240 to 223, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 46,071 of 232,360 (19.83%) to 45,889
of 232,212 (19.76%). Clone groups fall from 3,646 to 3,638. The declaration
comparison confirms 98 existing declarations and new reducer and automatic submission cases.
All 76 State, 2,162 Speech Runtime, 4,909 Dialogs, 155 Behavior and 347 Voice
App tests passed. One existing Behavior test remains skipped.

### Thirty-third follow-up batch

The comparison base is `927c59877c724394f8804573c115951b9947e183`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-8e3cddba207f2398`, `CM-94da519897169d58`, `CM-66a4ffee49a56c9d`, `CM-c2ed79b1d378bff6`, `CM-f32d54999a05773e`, `CM-aa000329e5defcaa` | Selection state and owner tests group route behavior, confirmation, result closure, and state operations. All 18 and 14 declarations and bodies and all 25 inline data rows match. |
| T010 | `CM-c346fe0c6eac8d9a`, `CM-c535f35ada05c51b`, `CM-735593d67fe09817` | Transcript interpretation cases have focused scenario fixtures. All 22 declarations, 21 data rows and 81 assertions match. |
| T010 | `CM-c11988dfa2dde74d`, `CM-b731216a39dddbd5` | The microphone test doubles keep feature and recording-operation state with their corresponding controls. Field counts fall from 11 to six and from ten to seven. All 90 focused cases passed. |
| T010 | `CM-dcdf45dd8f385851` | Field access owns visibility, enablement and read-only overrides while the parent continues to own revisions and ID validation. Snapshot restore updates the existing dictionary views. The parent field count falls from ten to eight. |
| T010 | `DUP-WAKE-SETUP-WORKFLOW-MOCKS` | Wake setup tests reuse equivalent strict mock configuration. The former 276-token match is gone and all seven focused tests pass. |
| T010 | `CM-df01f1de148920db`, `DUP-CHARACTER-WORKFLOW-CONTEXT` | Digit and spelling tests use one fixture for the same multilingual form. The fixture preserves independent contracts and the supplied wake forms. Coupling falls from 53 to 34 and the former 275-token match is gone. All 219 scoped tests passed. |

The count falls from 223 to 210, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 45,889 of 232,212 (19.76%) to 45,608
of 232,158 (19.65%). Clone groups fall from 3,638 to 3,618. The declaration
comparison confirms 66 original declarations. All 2,162 Speech Runtime,
4,909 Dialogs, 155 Behavior and 347 Voice App tests passed. One existing
Behavior test remains skipped.

### Thirty-fourth follow-up batch

The comparison base is `b7a264a89222ebb1ce89351fe7d16aef9de685f1`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-adb9eb08e682a4a8`, `CM-82af6db677a02cf7` | Scripted and queued test input keep capture state with their respective capture owners. Fields fall from ten and 11 to six each. Their callable methods and queue order remain available to existing test callers. |
| T010 | `DUP-ANCHORED-TEXT-COMMAND` | Wake-prefixed and explicit-prefix text tests share the same anchored command scenario. Both original declarations, utterances and telemetry assertions remain. The 272-token match is gone. |
| T010 | `DUP-SELECTION-CONFIRMATION-RENDERING` | Form and app confirmation tests share expectations for the same typed rendering path. Both model IDs, register markers, all 13 assertions and candidate order match. The largest match falls from 265 to 52 tokens. |
| T010 | `CM-6b30a7678f687f5f`, `CM-cb2f6c13f93e781e`, `CM-d4c15b3d66d43869` | All 18 speech-turn declarations and bodies match across capture, recognition and turn fixtures in one serial collection. |
| T010 | `CM-d23832435a5ece25`, `CM-21e9712f0bf2e251`, `CM-414872a158179cee`, `CM-63305a3ea1f3bc0f`, `CM-4a8a5b68a64d6d3e`, `CM-5303d0468d95daa4` | Context loader and input cue cases retain their 26 declarations and behavior in five focused fixtures. |
| T010 | `CM-44bc63143989a9d2`, `CM-9d9a32509e6844b9`, `CM-b6487ff090db5dd6` | Form policies consume the existing live field access, language and rollback owners. Existing dictionary views, validation and localization behavior are preserved. All three constructor limits pass. |
| T010 | `CM-56306fdc3fd9e2e4` | Reuse the outbox infrastructure already passed to the constructor. Fields fall from 19 to 14. The identity-state follow-up owns the remaining closure, with atomic checkpoint and owner registration, wakeups and recovery ordering as its acceptance cases. |

The count falls from 210 to 196, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 45,608 of 232,158 (19.65%) to 45,491
of 232,128 (19.60%). Clone groups fall from 3,618 to 3,615. The declaration
comparison confirms 127 original declarations. All 343 Forms, 2,162 Speech
Runtime, 4,909 Dialogs, 155 Behavior and 347 Voice App tests passed. One existing
Behavior test remains skipped.

### Thirty-fifth follow-up batch

The comparison base is `0c990989cc32693693bb9f2fa47d8c7fcc04af02`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-56306fdc3fd9e2e4` | One outbox state owner coordinates checkpoint and owner registration, wakeups, quarantine and recovery under the same gate. Lease release still precedes owner removal and durable deletion precedes local commit notification. The outbox has eight fields. All 153 focused cases passed before and after. |
| T010 | `CM-17bc38766ba4c12c`, `CM-e8df8806e102fb77`, `CM-e0fbeda40355c629` | The date flow takes its field turn directly and parsing uses its actual command inputs. The three methods have four, four and five arguments. All 154 focused cases passed. |
| T010 | `CM-9c7e4f5436762b87`, `CM-33ebc61659678cf9` | Date entry and confidence tests share capture setup and a typed field example. All 19 declarations remain in one serial collection. |
| T010 | `CM-3dda473319b672ee`, `CM-1a66669e31d81f40`, `CM-7553ddb66cddefce`, `CM-badaf2527a4355d6` | Acoustic dependencies belong to the detector owner. The language-offer fixture separates simulated inputs and outcome observations while retaining the original cases and the exact modeled language variants. |
| T010 | `CM-4cc00f4d018c1c93`, `DUP-CANCEL-HANDLER-SETUP`, `DUP-FIELD-PROPOSAL-HANDLER-SETUP` | Cancellation and proposal test setup is shared where the scenarios match. All eight declarations and assertions remain. The 253-token cancellation match is gone and the proposal match shrinks. |

The count falls from 196 to 185, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 45,491 of 232,128 (19.60%) to 45,444
of 232,232 (19.57%). Clone groups fall from 3,615 to 3,612. The declaration
comparison confirms 72 original declarations, parameters and attributes.
All 343 Forms, 2,162 Speech Runtime, 4,909 Dialogs, 155 Behavior and 347 Voice
App tests passed. One existing Behavior test remains skipped.

### Thirty-sixth follow-up batch

The comparison base is `307fd1fb99933538a49fb1d68404bfb45e739875`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-2005be9cb4c1a0a1`, `CM-001788d7c198cff1`, `DUP-PLAYBACK-TEST-SETUP` | Playback, transport, and interruption tests reuse the same playback setup. The original 18 cases retain their assertions. Coupling falls from 53 to 29 and maintainability rises from 14 to 26. The largest within-file playback match falls from 256 to 76 tokens. |
| T010 | `CM-8fc934fabaf72dbe`, `CM-df43c5e9f9572c12`, `DUP-CHARACTER-TRANSCRIPT-BRANCH-SETUP` | Digit and spelling branch tests share speech and field-turn setup for six cases. Coupling falls from 45 to 26 and from 50 to 32. The largest cross-fixture match falls from 253 to 90 tokens. |
| T010 | `CM-c5707a5a5864e45b` | Date component branch and driver tests share the parser and speech capture setup. The capture queue, confidence, no-speech results and locale-specific input remain scenario-owned. Branch test coupling falls from 49 to 38. All 24 focused cases passed. |
| T010 | `CM-1a3decc90c5b769c`, `CM-3b5ad49850adbc3e` | A navigation move returns its previous and target field together. The executor uses the existing state adapter for field and group navigation. Both internal entry points now take six arguments. All 90 focused cases passed. |

The count falls from 185 to 178, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 45,444 of 232,232 (19.57%) to 45,073
of 232,027 (19.43%). Clone groups fall from 3,612 to 3,579. The declaration
comparison confirms 42 original declarations, parameters and attributes.
All 343 Forms, 2,162 Speech Runtime, 4,909 Dialogs, 155 Behavior and 347 Voice
App tests passed. One existing Behavior test remains skipped.

### Thirty-seventh follow-up batch

The comparison base is `344ac581e0b1594ebc9638204e8b1924a82d0d05`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-708656e190c09ad7` | The multi-slot parser owns preferred input modes and canonical parsing for one field. Candidate extraction and localization order are preserved. The extractor constructor takes six arguments. All 62 focused cases passed. |
| T010 | `CM-403fefdbbb873108`, `CM-e6ae336332335f8c`, `DUP-SELECTION-CONFIDENCE-RECOVERY` | App and form tests share the recording scenario and ordered repair assertions. The independent catalogs, prompts and dialog entry points remain. All 63 transcript and confidence pairs and 14 declarations match. The former 257-token repair span has one implementation. All 28 focused cases passed on both source versions. |
| T010 | `CM-99ad50d5fb9c8821`, `CM-f6685dd5c6a1a548` | Keyterms and capture timeouts have focused fixtures. They share strict speech setup and a typed field scenario. Five declarations, nine data rows and 14 assertion or verification expressions match. Coupling falls from 69 to 27 and maintainability rises from 12 to 38 in the keyterm tests. |
| T010 | `DUP-UNUSED-VOICE-CALL-INVOKER`, `DUP-VALIDATED-TEST-SCOPE` | Remove the unreferenced Voice App invoker and give the identical validated DI scope one test-only owner. The 243- and 232-token matches are gone. The retained invoker is byte-identical and all 12 DI scope calls use the same validation and cleanup. |

The count falls from 178 to 173, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 45,073 of 232,027 (19.43%) to 44,554
of 231,794 (19.22%). Clone groups fall from 3,579 to 3,528. The declaration
comparison confirms 20 original declarations, parameters and attributes.
All 2,162 Speech Runtime, 4,909 Dialogs, 155 Behavior and 347 Voice App tests
passed. One existing Behavior test remains skipped.

### Thirty-eighth follow-up batch

The comparison base is `d9d9428d863d3a0f0c8d04936b71d36b9e3121fd`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-364cfbcacf840c9d`, `CM-92adbd529aec6598`, `CM-386eedb91785ce60`, `CM-8540cd75d0be3c06`, `CM-98985e0706f3f20e`, `CM-be63ae90186f0d05`, `CM-9e27139f77cb4d69`, `CM-7177e7be68b5d85d` | State transitions, status feedback, input modes and constraint prompts have focused scenarios. The original 66 test bodies, 39 inline rows and two member data generators match. Each original fixture retains one serial collection. |
| T010 | `CM-aacacca4de454939`, `CM-e9dd3a5c256fb7a5`, `CM-05fee438243218a9`, `CM-fb269761ac1a95d8`, `CM-671ec8bac729353a`, `CM-a3c2054288e26aa5`, `DUP-FIELD-HELP-SPEECH-SETUP` | Retry feedback, spoken lexicon validation and field help are grouped by behavior. All 60 original declarations, 34 inline rows and 256 assertions match. The two shared help matches fall from 224 to 148 tokens and from 216 to 140. |
| T010 | `DUP-LOCALIZED-NUMBER-WORD-COLUMNS` | Map the five language columns once. All 22 independently constructed rows, their order, and their 110 word values match. The largest match in the file falls from 384 to 186 tokens. The 69 duplicated lines within the file remain. |
| T010 | `DUP-CQRS-LOCALIZED-FIELD-MODELS` | Three test fixtures share German string field and variable construction. An exact comparison covers seven serialized contracts and 21 raw JSON elements. All ten test bodies match. The original 248- and 224-token matches are gone. |

The count falls from 173 to 159, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 44,554 of 231,794 (19.22%) to 44,387
of 231,769 (19.15%). Clone groups fall from 3,528 to 3,519. The declaration
comparison confirms 136 original declarations, parameters and attributes.
All 2,162 Speech Runtime, 4,909 Dialogs, 155 Behavior and 347 Voice App tests
passed. One existing Behavior test remains skipped.

### Thirty-ninth follow-up batch

The comparison base is `4b8d0ff4d9ec0e05671a027251578c27765e3bb1`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-68c7b2a2f7826d58`, `CM-01409b32b73e63f2`, `CM-a21c69431c9bea9b`, `CM-5814615deb676491`, `CM-00c51afd743eb630` | Capture ownership, session lifecycle and wake telemetry tests use behavior-specific fixtures. All 47 original declarations and test bodies and 11 inline rows match. Each original fixture retains its serial collection. |
| T010 | `CM-2be9fdcc20215395`, `CM-f8f599be77b5373c` | Dialog host tests group lifecycle, push and replace, pop, and event dispatch behavior. The 31 original declarations remain. Maintainability rises from 11 to at least 29, and each fixture has at most ten public methods. |
| T010 | `DUP-LANGUAGE-TESTER-STREAMING-SETUP` | Successful streaming cases share strict session setup. Each case retains its own events, start and stop assertions and displayed transcript. The largest within-file match falls from 248 to 210 tokens. |
| T010 | `CM-0a76516736052470` | Voice interaction registration follows the existing composition helpers for context, global commands, transcript processing, field completion and dispatch. All 119 flattened registration statements match in order. The public extension signature, null guard and collection identity remain. Coupling falls from 99 to seven. |
| T010 | `TEST-VOICE-PLAYBACK-TIMEOUT-CLOCK` | The hosted forwarder test observed one of the two expected streams when its wall-clock budget expired during preparation. The same playback runner now uses a test clock that advances on each stalled read. The case retains its two opened and disposed streams, two playback errors, failure publication, three cues and alert assertions. |

The count falls from 159 to 151, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 44,387 of 231,769 (19.15%) to 44,364
of 231,863 (19.13%). Clone groups rise from 3,519 to 3,521. The declaration
comparisons confirm 87 original declarations, parameters and attributes.
All 76 Speech State, 2,162 Speech Runtime, 4,909 Dialogs, 155 Behavior and 347
Voice App tests passed on the refactor. The qualified clock correction passed
all 2,162 Speech Runtime and 347 Voice App tests again. One existing Behavior
test remains skipped.

### Fortieth follow-up batch

The comparison base is `9b5406c73becf7a3b9bcd5605a7e4f1047293416`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-7cd0f4d364101111`, `CM-0a6f091a2f952e69` | Field-turn feedback and rejection input group values used together. Both internal entry points take seven arguments. All 27 construction sites and three announcement sites retain their state, event order and cancellation. All 43 focused tests passed. Shared setup retains separate privacy and escalation behavior and keeps the six affected test coupling values at or below baseline. |
| T010 | `CM-9d644fd56195c3bf`, `CM-d7e6c0124e1579b5` | Form projection owns answerable-field selection, and silent input delegates surface observation. Validation, rollback, focus and observation order remain. Coupling falls from 44 to 34 and from 45 to 37 in the scoped checks. All 198 focused cases passed on both versions. |
| T010 | `CM-73ae93972524c739`, `CM-fe013f5e02899d51`, `CM-7e4415a8995987c9`, `CM-6828f8f7d718c799` | Action tests are grouped by behavior in one serial collection. Status test state groups its counters while retaining nullable IDs and default indices. The 31 action declarations and bodies and four status cases match. |
| T010 | `DUP-LOCALIZED-RUNTIME-FIXTURE-CONTEXT` | Runtime and transcript tests reuse the localized field and context factory. Serialized models and settings match, including both independent ID sets, privacy, retries, dictionary comparers and fresh objects. The 247-token match is gone. |

The count falls from 151 to 143, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 44,364 of 231,863 (19.13%) to 44,132
of 231,766 (19.04%). Clone groups fall from 3,521 to 3,505. The declaration
comparison confirms 70 original declarations, parameters and attributes.
All 343 Forms, 2,162 Speech Runtime, 4,909 Dialogs, 155 Behavior and 347 Voice
App tests passed. One existing Behavior test remains skipped.

### Forty-first follow-up batch

The comparison base is `450308b31ba9f0546fa1df81b95b5dd1bdc06dbf`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-9eefa985d0eabbac` | A lexical wake capture carries its transcript and timestamp together. The resolver takes seven arguments and retains ordering, stitch resets, correlation and cancellation. All 149 focused cases passed before and after. |
| T010 | `CM-cd168121e3154ed3`, `CM-e1c0b1513ee1bf9c`, `CM-b7f6ea31d862f715`, `CM-946ebccdd13401a1`, `CM-f914d0edc489e7e0`, `CM-514b3d95bef53794` | Catalog parser, language confirmation and ambiguity scenarios use focused fixtures. All 45 test declarations and 109 theory rows retain their bodies, localized inputs, prompt and telemetry assertions and existing serial behavior. |
| T010 | `DUP-NAVIGATION-LOCALIZED-FORM-MODELS`, `DUP-ADDITIONAL-PROPOSAL-CANCELLATION-SETUP` | Share typed navigation model construction and the proposal cancellation scenario. All 19 model pairs and five proposal cases match. The 244- and 236-token matches are gone. |
| T010 | `CM-7cf3c877b2260ee1`, `CM-724d895f6578b9cb` | Confirmation reask tests give the dialog model, handler and turn setup separate owners. Coupling falls from 77 to 39 and from 67 to 36. The 74 related cases retain their assertions and mock verifications. |

The count falls from 143 to 134, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 44,132 of 231,766 (19.04%) to 43,918
of 231,760 (18.95%). Clone groups fall from 3,505 to 3,487. The declaration
comparison confirms 51 original declarations, parameters and attributes.
All 2,162 Speech Runtime, 4,909 Dialogs, 155 Behavior and 347 Voice App tests
passed. One existing Behavior test remains skipped.

### Forty-second follow-up batch

The comparison base is `19305f5b973816a9f04b56253f89c50577da57c4`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-dee9b5c5a89e47cb`, `CM-26e4aa69f5ae0410`, `CM-cf01528166529ad4`, `CM-6e8a9b476a9737c1` | Accumulation, anchored command and bare-anchor cases use focused turn setup and scenario fixtures. The original declarations and inputs retain their routing, capture, fallback and privacy behavior. |
| T010 | `DUP-FIELD-TURN-AND-MODE-MODELS` | Field turn and input-mode fixtures reuse context and single-field definition construction. Independent group IDs and raw input-mode JSON remain explicit. Model snapshots match and all 24 focused cases passed before and after. The scoped 242- and 232-token matches are gone and the remaining match has 91 tokens. |
| T010 | `CM-13ae8b9fdbf8ea08`, `CM-22870875f175e646`, `CM-8837386d312422a8`, `CM-984ba73e5e2ae99b`, `CM-140ff122ecaee39f` | Runtime and Behavior context test factories use existing dependency groups and local wake-runtime setup. Both factories take seven arguments. Coupling falls from 63 to 35 and from 54 to 29. A source comparison preserves all 408 original expressions across 33 calls. The catalog workflow retains the same calling inputs after its earlier move. |
| T010 | `CM-6f43de4268f81f6a`, `CM-50fde5bd87f3009a`, `CM-d6796173d8b531e8`, `CM-c461ed95702f81ab`, `CM-014a7d4a7be5f43c`, `CM-eff46eed70a13572` | Rule evaluation, telemetry model and task-card cases group by behavior. All 40 declarations and 38 inline rows match, as do table rows, member enumerators, serialized models and assertions. Each test family retains its serial collection. |
| T010 | `TEST-RULE-TABLE-REGEX-BOUND` | The two rule-table comparison patterns have an explicit one-second execution bound. Their patterns, regex options, inputs and expected results remain. |

The count falls from 134 to 119, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 43,918 of 231,760 (18.95%) to 43,593
of 231,625 (18.82%). Clone groups fall from 3,487 to 3,476. The declaration
comparison confirms 123 original declarations, parameters and attributes.
All 2,162 Speech Runtime, 4,909 Dialogs and 155 Behavior tests passed. All
4,909 Dialogs tests passed again on the exact regex-bound correction. One
existing Behavior test remains skipped.

### Forty-third follow-up batch

The comparison base is `4449232d6acd13d1b6dac3978c3b9049b372916a`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-9ea9dafa53d9e2f5`, `CM-7cace95ccebe04c7`, `CM-c7296639eaa560d5`, `CM-b8109638b9b5c12a`, `CM-e8df1fcc5a1f3c63` | Playback tests are grouped by fault phase and mapper tests by mapping direction and response. The original 23 declarations, 24 theory rows and 78 assertions match. The cancellation and stream disposal observations remain. |
| T010 | `CM-1052506987343c3a`, `CM-aeff12660e9604ca`, `CM-026e02f1cccd3ab7`, `CM-1d7ecfd9df53f701` | Field rejection, readback and ambiguity tests use focused field and turn setup. Coupling falls from 87 to 34, from 64 to 32, and from 48 to 21. All 16 declarations, 14 inline rows and nine mock verifications match. All 49 focused cases passed before and after. |
| T010 | `CM-342d5b15af52f1c9`, `CM-231974322f54ad29`, `CM-94ac501eb31ed7f0`, `CM-57db0ccb4306fe3d`, `CM-14f2a6a1993b8500`, `CM-4818f8769b81d793`, `CM-b184b37b79db4850`, `CM-d9355e28454cf254` | Session entry cases group activation, cancellation, language offer and recovery behavior. All 80 declarations, 126 theory rows and 169 ordered assertions match. Each split family retains one serial collection. |
| T010 | `CM-9a51cfa3614ffe8d`, `CM-9f468027dff73561`, `CM-8a8a217ce3b8b60a`, `CM-2d3d5d6dbd16968f` | Closing review owns capture, command and state scenarios. Navigation invariants reuse existing test models. All 16 declarations, five rows, 38 assertions and original mock expectations match. |
| T010 | `DUP-FORM-DISCOVERY-FIELD-SETUP`, `DUP-DRAWER-CLOSE-SCENARIO` | Reuse localized field construction and the existing layout rendering helper. The two form models serialize identically. Seven drawer tests preserve their UI actions and assertions. The corresponding longest matches fall from 227 to 64 tokens and from 222 to 89. |

The count falls from 119 to 98, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 43,593 of 231,625 (18.82%) to 43,248
of 231,405 (18.69%). Clone groups fall from 3,476 to 3,447. The declaration
comparison confirms 147 original declarations, parameters and attributes.
All 2,162 Speech Runtime, 4,909 Dialogs, 155 Behavior and 347 Voice App tests
passed. One existing Behavior test remains skipped.

### Forty-fourth follow-up batch

The comparison base is `550a17bf373294eca36f034231e44aab5b238d8a`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-c1ad63189bde11cc`, `DUP-SPEECH-RECOGNITION-RPC-SETUP` | Registration checks reuse the validated scope and focus on service lifetime and identity. Coupling falls from 70 to 19. Strict speech recognition setup shares the real request and reply wiring. All 13 original cases and expectations match. The 214- and 205-token matches are gone. |
| T010 | `CM-f87bfe75d00fdadd`, `CM-d9c6fdb59542f1f9`, `CM-182d8e6c4c74badf`, `CM-0aa66cdb33ec7e98` | Selection tests group no-input outcomes, prerequisites, confirmation, launch and navigation. The test factory takes six arguments and all four original trace defaults remain. The 21 declarations, eight theory rows and 70 scoped assertions match. |
| T010 | `CM-837baef05058ed92`, `CM-31075ba3af8447d2`, `CM-0580b2558e852710`, `CM-433c14e23c690357`, `CM-def7b3689c12c509`, `CM-2298c3c0f92812d8` | Wake tests separate phrase and reason handling, stitching, arbitration and miss feedback. All 69 original declarations and bodies, 67 inline rows and 15 member-data rows match. Each family retains its serial collection. All 136 focused cases passed before and after. |

The count falls from 98 to 87, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 43,248 of 231,405 (18.69%) to 42,964
of 231,292 (18.58%). Clone groups fall from 3,447 to 3,426. The declaration
comparison confirms 111 original declarations, parameters and attributes.
All 2,162 Speech Runtime, 4,909 Dialogs and 155 Behavior tests passed. One
existing Behavior test remains skipped.

### Forty-fifth follow-up batch

The comparison base is `2e621505dd182bf4067413d286a722a1bf30cdd1`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-2d477fab053033aa`, `CM-395855b9d3697800`, `CM-151a6a145d47c017`, `CM-804dd302d936a465` | Silent-input requests share field target construction and wake events carry evidence together inside the private constructor. The private constructors take four, six and five arguments. Public members, validation order, string and collection behavior and event properties remain. |
| T010 | `CM-b06e19541e3a3c35`, `CM-60453bb6e2627793`, `CM-f623b801714b4642`, `CM-a45de2da938af331`, `CM-fb93a445ac5bec94`, `CM-b83809b7062af54e`, `TEST-DATE-PARSER-FIXTURE-ACCESS` | Spoken-value, date, classification and normalization scenarios are grouped by behavior. The 84 original declarations and bodies, 249 inline rows, six model-data declarations and 138 assertions match. The parser field is shared among derived tests in the same assembly. |
| T010 | `CM-fd342c5d461e5eaa`, `CM-1a9b79b8a0c1013c`, `CM-4f1a12e0b8d1debc`, `CM-a181d70bb98101d1` | Localization, model text, phonetics and application matching tests use focused fixtures. All 74 declarations and bodies, 29 rows and 124 assertions match. Each original family retains a serial collection. |
| T010 | `DUP-CATALOG-CLIENT-SELECTION-MODELS` | Forms and Speech Runtime link the same test-only selection dialog and profile model. All six payloads match byte for byte, including independent catalog tags and fresh object graphs. The test clients retain their original handlers, resolution and assertions. The scoped longest match falls from 223 to 169 tokens. |
| T010 | `CODE-SILENT-INPUT-TARGET-EQUALITY` | The internal readonly field target uses a record struct, which supplies typed equality for the same four immutable identifiers. Existing request and event tests exercise the factories and properties. |

The count falls from 87 to 73, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 42,964 of 231,292 (18.58%) to 42,849
of 231,303 (18.53%). Clone groups fall from 3,426 to 3,425. The declaration
comparison confirms 160 original declarations, parameters and attributes.
All 343 Forms, 2,162 Speech Runtime, 4,909 Dialogs, 155 Behavior and 347 Voice
App tests passed. One existing Behavior test remains skipped.

### Forty-sixth follow-up batch

The comparison base is `0324176a7d7d84f8e26e848a3ce0ef819ac8460f`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-085d39317f941acf`, `CM-5990722719166b12`, `CM-9eb71fa70bc8b3b6` | Pacing signal details share a payload type. The existing field telemetry contract carries the short overload. A scoped listening owner coordinates attempt counters and pending values. Both serializers match across 2,100 cases. Focus, command and cleanup sequences retain their original order. |
| T010 | `CM-0d8ad333ea9b549a`, `CM-c424f1b501e67ae8`, `CM-a7fb31320cc0cd1b` | Catalog matching uses seven phrase operations and five prefix or number operations. Classifiers consume the matching role they need. The parser's intent priority and scope remain. Language, candidate and intent results match across 9,400 cases. The router tests use the shared parser fixture, which also clears their coupling finding. |
| T010 | `CM-21d198ed617c9948`, `CM-dc920d59ed86cdf5`, `CM-7329d6a3c4ee9f9a`, `CM-088102597ef68bae`, `CM-88274c1e7f2ee53d` | Navigation, value constraints, confirmation, submission and shared variable scenarios use their own test groups. All 76 declarations and bodies, 52 theory rows and 122 assertions match. All 112 focused cases passed on both versions. |
| T010 | `DUP-NEXT-BACK-STATE`, `DUP-SELECTION-PROMPT-CATALOG-FIXTURE` | Forward and backward navigation share the identical field-state implementation. Prompt-provider tests use the existing catalog model fixture with their 14 original prompt IDs in order. Both serialized models match. The 215- and 213-token clone groups are gone. All 41 focused cases passed on both versions. |
| T010 | `CODE-OUTBOX-COMMIT-LEASE-RELEASE` | A completed cleanup keeps its receipt available until the local owner releases its lease. Starts for that identity receive the existing busy result during release. The commit completes after cleanup and release, and a failed release preserves the durable commit outcome. The controlled release reproduced two cache lookup failures in the prior implementation. Both release outcomes and the restored committed receipt pass after the fix. |

The count falls from 73 to 62, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 42,849 of 231,303 (18.53%) to 42,707
of 231,402 (18.46%). Clone groups fall from 3,425 to 3,420. All 144 original
test declarations, parameters and attributes match. Two new declarations
provide three regression cases. All 4,912 Dialogs, 2,162 Speech Runtime and
155 Behavior tests passed. One existing Behavior test remains skipped.

### Forty-seventh follow-up batch

The comparison base is `46aa8ca6db9f0db598310e250a45599a7d19d569`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-44943e206b732974`, `CM-019756a47eca8f7b`, `CM-9bbabed77ba1abbf`, `CM-cce2d079e7ce1b70`, `CM-197b605363ed06b7`, `CM-5409aa3ea8a865bd` | Capture terminal, playback, diagnostics and microphone tests use focused fixtures. All 74 test declarations, 14 theory rows, 193 assertion calls and exact PCM match. All 84 focused cases passed on both versions. |
| T010 | `CM-6c322077a6969dd8` | The example state reducer routes ambiguity, spelling, field values, numeric codes and confirmations to their owners. Maintainability rises from 2 to 38. All 25 original method bodies and 76 State cases match. |
| T010 | `CM-a134580c8320f5b6`, `CM-2c9dc7a0d19de9fa` | Speech test doubles expose queue and script setup through dedicated roles. Capture and recognition queues keep FIFO, exception, cancellation, pause and counter behavior. Public methods fall from 15 to 10 and 14 to 9. All 299 focused cases pass on both versions. |
| T010 | `CM-b420fc0d46f07c92` | The internal form runtime implements its existing operation roles explicitly. The factory returns the same runtime under its existing interface and the composition owns executor dispatch. All 34 operations and three accessors preserve their delegation and state identity. Concrete public methods fall from 34 to zero. |

The count falls from 62 to 52, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 42,707 of 231,402 (18.46%) to 42,643
of 231,559 (18.42%). Clone groups fall from 3,420 to 3,414. All 457 original
test declarations, parameters and attributes match. All 76 State, 2,162 Speech
Runtime, 4,912 Dialogs and 155 Behavior tests passed. One existing Behavior
test remains skipped.

### Forty-eighth follow-up batch

The comparison base is `7679ef8a4daef3237801cf31894659319061377a`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-3e080f660cd91d6c`, `CM-1551f37a2d645f84`, `CM-b67d73ed606dd6e8`, `CM-620c5905fa96c5fc` | Speech Runtime uses focused trace-dialog and contract-response fixtures, settings cases and telemetry roles. All 13 request paths and response hashes, the original trace instance and the ordered telemetry stream match. All 86 focused cases pass on both versions. |
| T010 | `CM-5c96eb5a1924f5ca`, `CM-db75c350f1d3de70`, `CM-68341893d7f11a97`, `CM-0d81b4c51cf863cf` | Typed command fixtures own back, language, cancellation and input-mode setup. All 23 declarations, 86 assertions and verifications and 37 mock arrangements match. All 31 focused cases pass on both versions. |
| T010 | `CM-738a0d2bd69dad36`, `CM-6f2bd9be1a79c02f`, `CM-be39983f3ceeae0b`, `CM-acdfe34362392bb7`, `CM-8b49685db63e2df1` | Behavior scenarios use focused contract and pause/resume fixtures. Recorders implement their existing roles and preserve state identity, event order and lifecycle. All ten focused cases and three behavior probes match. |
| T010 | `CM-c9b05fd215088248`, `CM-7c1027e2d9004f37`, `CM-8871ec8028c39336`, `TEST-OPERATIONAL-PROBE-FIXTURE-COUPLING` | The outbox factory uses typed configuration and a focused operational probe entry point. Checkpoint and producer scenarios preserve all 118 rule rows, order and assertions. All 181 focused cases pass. The producer theory has one discovery entry and executes all 15 original rows. |
| T010 | `DUP-SESSION-PROMPT-EXPECTATIONS`, `DUP-CONFIRMATION-RETRY-SETUP`, `DUP-LANGUAGE-TESTER-STREAM-SETUP` | Assistant scenarios reuse the ordinal prompt assertion, confirmation retries use one capture and observer fixture, and language streaming tests reuse common session setup. The 218-, 213- and 210-token groups are gone. All 14 original cases and ordered expectations match. |

The count falls from 52 to 36, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 42,643 of 231,559 (18.42%) to 42,066
of 231,357 (18.18%). Clone groups fall from 3,414 to 3,340. The 80 test
declarations include the one producer signature change. All 2,162 Speech
Runtime, 4,912 Dialogs, 155 Behavior and 347 Voice App tests passed. One
existing Behavior case remains skipped.

### Forty-ninth follow-up batch

The comparison base is `5943ee362311349d4a67e4ec85e1c8e7bff94299`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `CM-ecf26668b003d44b`, `CM-35feeb428ad08482`, `CM-f75d5ef2883a2da7`, `CM-68e05c301cee11e2` | Shared engine and command fixtures assemble the concrete context for navigation, status and application switches. All 24 source data snapshots match. All 99 focused cases pass on both versions, including all 23 assigned cases. |
| T010 | `CM-3e01ec02f427d661`, `CM-3ad6d3d27bd6bf27`, `CM-fd828a3e1ba14927`, `CM-fd9461ac85d275f7` | Form and catalog tests use a typed interpretation case, capture-specific cases, catalog theory data and the existing form state roles. All 77 theory rows and 105 assertions match, and 298 focused cases pass on both versions. Three catalog theories refer to the moved data by member type. |
| T010 | `DUP-FORM-PRIVACY-EXECUTION`, `DUP-STUDY-LINK-COPY-SETUP`, `DUP-CATALOG-AMBIGUITY-INPUT` | Privacy cases share dialog execution, study-link cases share service registration, and catalog cases share scripted input. Their reported matches fall from 208 to 53, 207 to 52 and 206 to 178 tokens. The remaining catalog match covers distinct description and launch behavior. All 68 assertions and their order match. |
| T010 | `DUP-ACCUMULATION-SPEECH-SCRIPT`, `DUP-CONFIDENCE-RECOVERY-EXPECTATIONS` | Digit accumulation uses the existing character-workflow speech setup, including signal-before-dequeue order. Form and application confidence scenarios share prompt order and early-launch assertions. Both original 206- and 203-token groups are gone. All 59 focused cases pass on both versions. |
| T010 | `TEST-CONFIDENCE-ASSERTION-OUTCOME-INDEX` | The shared prompt assertion supplies the exact outcome index to the launch check through its output parameter. Both paths still assert the same order, and launch exclusion scans the same prefix. |

The count falls from 36 to 28, with zero new or worsened findings and zero
parse errors. Duplicated lines fall from 42,066 of 231,357 (18.18%) to 41,704
of 231,185 (18.04%). Clone groups fall from 3,340 to 3,321. All 102 original
test names and parameters match, with the three existing catalog data sources
moved together. All 2,162 Speech Runtime, 4,912 Dialogs, 155 Behavior and 347
Voice App tests passed. One existing Behavior case remains skipped.

### Fiftieth follow-up batch

The comparison base is `3459d8741400a8b6c6b78fc12d3a7cc96550f257`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T010 | `DUP-FORM-DIALOG-SELECTION-SETUP`, `DUP-CHARACTER-CAPTURE-RECOVERY`, `DUP-BOUNDED-FORM-DIALOG-EXECUTION`, `TEST-DIALOG-EXECUTION-FIXTURE-COUPLING` | Selection tests share dialog setup, digit and spelling tests retain their exact fault and recording order, and a dedicated execution fixture owns the same timeout and diagnostics. The 201-, 197-, 199- and 198-token groups are gone. All 42 focused cases passed on both versions. |
| T010 | `DUP-FRESH-NAME-FIELD-CONTRACT`, `DUP-EMPTY-TRANSCRIPT-METER`, `TEST-AFFIRMATIVE-APPLY-FIXTURE-COUPLING` | Independent workflows share their identical fresh contract. Active projected and multi-slot data retain their original owners after removing a projection builder with no callers. Affirmative apply shares strict confirmation and verification setup while preserving the exact relisten sequence. All three empty-transcript tests subscribe and dispose separately through one identical listener. Its 194-token group is gone. |

The scan retains 28 inherited contract findings with zero new or worsened
findings and zero parse errors. Duplicated lines fall from 41,704 of 231,185
(18.04%) to 41,370 of 230,942 (17.91%). Clone groups fall from 3,321 to 3,268.
All 28 affected test declarations match. All 2,162 Speech Runtime, 4,912 Dialogs,
129 Contracts and 147 Service tests pass.

### Fifty-first follow-up batch

The comparison base is `1dbc4f3166ce9ab354a07fac72522b5a401a3752`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-VOICE-VALUE-CAPTURE-SCRIPT`, `DUP-CATALOG-AND-FORM-SELECTION-SETUP`, `DUP-FORM-CONTRACT-TEST-SHAPES` | Capture tests share and verify the same matcher expressions. Catalog and form selection reuse session setup, and contract tests use fresh shared builders for repeated field and group shapes. Original inputs, call order and expected values remain at their respective cases. |
| T012 | `DUP-GLOBAL-COMMAND-PARSER-SETUP`, `DUP-FORM-DIALOG-EMPTY-SESSION`, `TEST-EMPTY-SESSION-FIXTURE-COUPLING` | Parser tests use shared command setup. The dialog fixture owns its default session execution with the same locale, IDs, state and cancellation. The two affected test classes reuse the fixture they already call to construct the dialog and meet the existing coupling limit. |

Duplicated lines fall from 41,370 of 230,942 (17.91%) to 39,592 of 229,816
(17.23%). Clone groups fall from 3,268 to 3,082. The existing 28 findings
remain assigned to the contract migration. The scan reports zero new or
worsened findings and zero parse errors. Exact discovery matches for Speech
Runtime and Dialogs. All 150 affected declarations match, and all 2,162
Speech Runtime and 4,912 Dialogs tests pass.

### Fifty-second follow-up batch

The comparison base is `097d011c5a12a7a8ac317b4062b69cb212af9d70`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-TELEMETRY-REJECTED-PAYLOADS`, `DUP-FORM-DIALOG-CONTEXT-SETTINGS` | The existing Forms scenario owns fresh payload setup and the rejection and empty logger assertions for 24 facts. Context settings tests share the same German empty-state load and fixed clients. Original values, exceptional inputs and 33 context assertions match. |
| T012 | `DUP-CAPTURE-JS-PROTOCOL-AND-ARRANGEMENT`, `TEST-CAPTURE-DIAGNOSTIC-FACTORY-OWNERSHIP` | Ten interop doubles share tokenless forwarding and retain their token-bearing dispatch. Recordings and capture clients keep case-owned lifetimes. One enabled diagnostics factory serves both the capture client and active-capture tests. There are no new coupling findings. |
| T012 | `DUP-GERMAN-FORM-FIELD-GROUP-VARIABLE-FIXTURES` | Across 39 fixture sources, 82 field, group and variable constructions use the existing typed builder. The independent audit matched 298 serialized contract samples and their reference relationships across fresh builds. |
| T012 | `DUP-BEHAVIOR-SELECTION-RECOVERY-SCRIPTS` | Application and form selection reuse verified utterance sequences and ordered prompt checks. All 28 focused executions and both full dialog pipelines preserve confidence boundaries, distinct data, exclusion checks and cancellation. |

Duplicated lines fall from 39,592 of 229,816 (17.23%) to 38,329 of 229,151
(16.73%). Clone groups fall from 3,082 to 2,955. The 28 inherited findings are
unchanged and the scan has zero parse errors. All 188 affected declarations and
7,545 discovered case names match. All 2,162 Speech Runtime, 4,912 Dialogs,
343 Forms and 155 Behavior tests pass, with one existing Behavior skip.

### Fifty-third follow-up batch

The comparison base is `6b4b9418eaca235af923928c4b28e722d827ed6d`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-VALUE-PARSER-AND-RULE-SETUP`, `DUP-MDA-PREFLIGHT-MODELS-AND-WIRE-ASSERTIONS` | Form values and rules reuse fresh parsers and engines with the original inputs. Preflight and resolver tests share contract builders and ordinal enum assertions. The independent trace matched 112 records, including invalid source JSON and serialized model values. |
| T012 | `DUP-VOICE-APP-SETTINGS-AND-DISPOSAL-SETUP`, `DUP-BROWSER-DIAGNOSTICS-TEST-STATE` | App tests share registration and mock setup. The console test doubles share capture, polling, and validation, with each test project retaining its diagnostic-session and admission behavior. The Runtime trace cases still verify the original strict writes, failure handling and cancellation. |
| T012 | `DUP-GRPC-RECOGNITION-STREAM-SETUP`, `DUP-DIAGNOSTICS-ALLOWLIST-CHECK`, `TEST-GRPC-RECOGNITION-FIXTURE-RESPONSIBILITY`, `TEST-DIAGNOSTICS-ALLOWLIST-CALLER` | Endpoint builders and stream fixtures have separate owners. Original PCM wire data, cancellation and ordered event feeds match. Every allowlist assertion calls the shared comparison in the original direction and retains its exact message and field list. |
| T012 | `DUP-SELECTION-AND-FIELD-APPLY-SCENARIOS`, `TEST-FIELD-APPLY-SPEECH-FIXTURE-RESPONSIBILITY` | Selection tests reuse their two-candidate invocation. The field apply scenario supplies German prompt mocks with the same strict matchers and completed playback. The service construction fixture keeps its original responsibilities, and the inputs, thresholds and call sequence match. |

Duplicated lines fall from 38,329 of 229,151
(16.73%) to 35,973 of 228,214
(15.76%). Clone groups fall from 2,955 to 2,795.
The 28 inherited findings remain and the scan has zero new or worsened findings
and zero parse errors. All 270 affected declarations and 8,231 discovered
case names match. All 2,162 Speech Runtime, 4,912 Dialogs, 636 MDA Contracts,
347 Voice App, 147 Service and 93 Web HostSupport tests pass.

### Fifty-fourth follow-up batch

The comparison base is `d130cabb19a6f058319720b663d246ea39263f92`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-DIALOG-CONFIRMATION-AND-FIELD-CAPTURE` | Existing presenter and field fixtures own shared readback setup, successful name capture and strict German capture arrangements. The source comparison matched 285 assertion and verification expressions, capture order, prompt policies and privacy choices. |
| T012 | `DUP-DIALOG-TELEMETRY-CAPTURE-AND-RECEIPTS` | The existing telemetry fixture creates fresh per-case capture and checks the caller's indexed receipt before payload access. Replay matched 29 declarations, original values and ordered assertions. |
| T012 | `DUP-SPEECH-CAPTURE-SURFACE-LIFECYCLE-SETUP` | The shared capture surface fixture keeps controllers and subscriptions under each test's existing lifetime. All 15 declarations retain their callbacks, waits, warmup outcomes and failure checks. |
| T012 | `DUP-SCHEMA-KEYWORD-VALIDATION-SETUP` | Four schema fixtures use one compilation and validation setup with the original schemas, documents, strictness and issue assertions. The fingerprint matched 21 methods and all schema cases pass. |

Duplicated lines fall from 35,973 of 228,214 (15.76%) to 34,712 of 227,636
(15.25%). Clone groups fall from 2,795 to 2,666. The scan reports zero new or
worsened findings and zero parse errors. All 110 affected declarations and
7,206 discovered test names match. All 2,162 Speech Runtime, 4,912 Dialogs and
160 Schema Engine tests pass.

### Fifty-fifth follow-up batch

The comparison base is `8d5f00b83a75bb309a88609428969bf6f7ad5ab4`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-LOCALIZED-PROMPT-CONTRACTS`, `DUP-WAKE-SESSION-SETUP` | Prompt test contracts retain their localized values and exact selection. The wake cases share context setup and polling while preserving utterance order, settings writes, startup and test-owned disposal. |
| T012 | `DUP-STREAMING-CALL-AND-SESSION-FIXTURES`, `TEST-STREAMING-TEST-FIXTURE-RESPONSIBILITY`, `DUP-CAPTURE-ADMISSION-AND-TERMINAL-FIXTURES` | Shared speech transport helpers own PCM and duplex call setup. The capture scenarios retain pending acknowledgments, stop ordering, active timing and terminal state assertions. The test classes keep their scenario responsibilities. |
| T012 | `DUP-CATALOG-SELECTION-AND-INTENT-FIXTURES`, `TEST-CATALOG-LANGUAGE-LIST-SHAPE` | Common catalog defaults and routing setup preserve original ordered intents, prompts and language collections. The before and after probes matched serialized models, routing context and provider identity. |
| T012 | `DUP-FORM-DIALOG-LITERAL-PRIVACY-AND-RETRY-SETUP`, `TEST-FORM-DIALOG-ARRANGEMENT-RESPONSIBILITY`, `TEST-FORM-DIALOG-LOCALIZED-TEXT-IMPORTS` | Dialog creation and test arrangement retain separate owners. Original transcript order, constraints, privacy prompts, scenario data and timeout behavior match. The input and result probes matched all 30 fingerprints. |

Duplicated lines fall from 34,712 of 227,636 (15.25%) to 32,911 of 226,756
(14.51%). Clone groups fall from 2,666 to 2,502. The scan reports zero new or
worsened findings and zero parse errors. All 127 affected declarations and
7,202 discovered test names match. All 2,162 Speech Runtime, 4,912 Dialogs and
155 Behavior tests pass, with one existing Behavior skip.

### Fifty-sixth follow-up batch

The comparison base is `cf74ce3a7f273eae801851970821315becd482d5`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-STRICT-GERMAN-FORM-CONTRACT-HEADERS` | The typed test factory reuses the compatible German version-1 contract header. All 18 call sites preserve ordered lists, chosen language, constraints and caller-owned references. The before and after probes matched 186 contract snapshots. |
| T012 | `DUP-SELECTION-INVENTORY-COMPOSITION` | Form and application inventory prompts share stable-number composition and ambiguity thresholds. Their prompt names, single and empty selection behavior, localization and validation remain distinct where required. All 152 original and candidate scenario records matched byte for byte. |
| T012 | `DUP-VOICE-RESOURCE-AND-PREFERENCE-EFFECT-FIXTURES` | Shared test helpers preserve resource IDs, ordinal lookup, language ordering and strict effect workflow and message-bus verification. All scenario values and eight focused cases match. |

Duplicated lines fall from 32,911 of 226,756 (14.51%) to 32,316 of 226,537
(14.27%). Clone groups fall from 2,502 to 2,460. The scan reports zero new or
worsened findings and zero parse errors. All 53 affected declarations and 7,202
discovered test names match. All 2,162 Speech Runtime, 4,912 Dialogs and 155
Behavior tests pass, with one existing Behavior skip.

The local coverage check used the Dialogs suite and all three changed production
files. It passed with 84% changed-line coverage, 75% changed-branch coverage and
zero findings. The scope was partial. Full hosted coverage remains part of
integration acceptance.

### Fifty-seventh follow-up batch

The comparison base is `5161d37ee3e6df2166510e8dae82383d439728d7`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-TRANSCRIPT-CHOICE-AND-ACCUMULATION-TEST-SCENARIOS` | Shared parser and recovery fixture paths preserve input strings, aliases, choices, stable numbers, constraints and the original results. |
| T012 | `DUP-FORM-SPEECH-PLAYBACK-AND-TRANSCRIPT-SETUP` | The shared speech test fixtures keep the distinct recorder, playback, fault and cancellation paths. The original prompt, signal order, inputs and success or failure checks match. |
| T012 | `DUP-TELEMETRY-OUTBOX-VALIDATION-FIXTURES` | Outbox tests share equivalent construction and assertions, with fresh storage and the original receipt, timestamp, terminal and concurrency conditions in each case. |
| T012 | `DUP-SHARED-FORMS-CATALOG-CLIENT-TEST-DATA`, `TEST-LINKED-CATALOG-PROFILE-VERSION` | Both client tests and neighboring Forms scenarios use the existing linked catalog builder. Its typed outputs preserve original field order, profile version, language choices, caching and payload values. |

Duplicated lines fall from 32,316 of 226,537 (14.27%) to 31,548 of 226,215
(13.95%). Clone groups fall from 2,460 to 2,383. The scan reports zero new or
worsened findings and zero parse errors. All 81 affected declarations and
7,389 discovered test names match. All 2,162 Speech Runtime, 4,912 Dialogs and
343 Forms tests pass.

### Fifty-eighth follow-up batch

The comparison base is `41764729c708ce013d9fc51837715ae0baff8033`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-CQRS-NAVIGATION-TEST-SETUP`, `DUP-VOICE-PROMPT-ID-TEST-MODEL` | Navigation commands share test context. Prompt identity tests reuse their compatible model defaults. Command roles, traces, original IDs, response order and values match. |
| T012 | `DUP-IN-SESSION-PREFERENCE-BEHAVIOR-FIXTURES` | Language and politeness scenarios share startup and the command-dialog test double. Each retains the original state transition, spoken feedback, waits and lifetime. |
| T012 | `DUP-SPEECH-PROXY-ANNOUNCEMENT-TEST-LIFETIME` | Proxy tests share equivalent call and stream plumbing. Requests, deadlines, cancellation, announcement policy, completion events and assertions stay with their respective scenarios. |
| T010 | `TEST-SESSION-ENTRY-WALL-CLOCK` | The five timing cases keep their original Stopwatch interval and strict 500 ms bound. On failure, they print record, recognition, offer-save and TTS markers and process-wide counters. Three 650 ms hold placements each failed the same five timing rows and localized the delays. Three unmodified phase-test runs each passed all 30 cases. |

Duplicated lines fall from 31,548 of 226,215 (13.95%) to 31,178 of 226,129
(13.79%). Clone groups fall from 2,383 to 2,358. The scan reports zero new or
worsened findings and zero parse errors. All 41 affected declarations and 7,295
discovered test names match. All 2,162 Speech Runtime, 4,912 Dialogs, 155 Behavior
and 93 Web HostSupport tests pass, with one existing Behavior skip.

### Fifty-ninth follow-up batch

The comparison base is `0edb60063e7812e0d397c93d8313db0cf889812c`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-MICROPHONE-JS-GATE-FIXTURES` | Shared interop dispatch and call history preserve first-write gating, cancellation, release, reacquisition and each microphone double's original session lifecycle. |
| T012 | `DUP-SELECTION-PROVIDER-AND-ORIENTATION-TEST-MODELS` | Application and form selection tests share confirmation model inputs. The typed German orientation fixture preserves original prompt IDs, lookup, locale and expected output. |
| T012 | `DUP-DIAGNOSTICS-REGISTRATION` | Four diagnostics routes reuse the existing request handler for POST registration. Baseline and candidate route probes produce the same 60 records. Four additional in-process HTTP cases cover route metadata, invalid payload responses and allowlisted logging. |

Duplicated lines fall from 31,178 of 226,129 (13.79%) to 30,832 of 225,926
(13.65%). Clone groups fall from 2,358 to 2,345. The scan reports zero new or
worsened findings and zero parse errors. The nine existing affected
case declarations and 7,295 discovered test names match. Four additional route
cases are discovered. All 2,162 Speech Runtime, 4,912 Dialogs, 155 Behavior and
97 Web HostSupport tests pass, with one pre-existing Behavior skip. The local
changed-line coverage check covers all 14 changed coverable lines in the five
endpoint files using all 97 Web HostSupport tests. This check is scoped to the
endpoint files and the Web HostSupport test project.

### Sixtieth follow-up batch

The comparison base is `da5968027ae9d5c1b0d8be28e472d26fa5a85ad4`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-FORM-STATE-TRACKER-AND-PARSED-COMMAND-SETUP` | Tracker and parsed-command tests share fresh strict dependencies and common transitions. Original groups, telemetry, command text, next-command matching and assertions match across 78 edited cases. |
| T012 | `DUP-FORM-DIALOG-CAPTURE-RECOVERY-AND-TEXT-ROUTING` | Speech capture and text routing cases reuse the dialog arrangement. The original 19 target cases retain recording and transcript order, confidence, dependencies and transition checkpoints. |
| T012 | `DUP-ASSISTANT-PLAYBACK-ACKNOWLEDGMENT-FIXTURES` | Playback coordinator and lookback cases share strict setup. TTS tests share PCM preparation. Ordered traces match across 53 cases for lookback cursor and writes, enqueue and drain admission, and cancellation checkpoints. |

Duplicated lines fall from 30,832 of 225,926 (13.65%) to 30,274 of 225,701
(13.41%). Clone groups fall from 2,345 to 2,285. The scan reports zero new or
worsened findings and zero parse errors. All 86 affected case declarations
and 7,046 discovered test names match. All 2,162 Speech Runtime and 4,912
Dialogs tests pass.

### Sixty-first follow-up batch

The comparison base is `fe3894b699016f23febf7474a96785e93bd1611a`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-SPEECH-GRPC-PROVIDER-AND-VALIDATION-FIXTURES` | PCM request and provider setup are shared across gRPC recognition tests. The synthesis fixture owns request and recording arrangements. Original error, format, timeout, diagnostic metadata and mock expectations match. |
| T012 | `DUP-MDA-AND-FORMS-TEST-DOCUMENTS` | Forms and MDA catalog cases reuse local document and field fixtures. Twenty-two original and candidate model and projection snapshots match. |
| T012 | `DUP-VOICE-APP-LAYOUT-AND-ANNOUNCER-FIXTURES` | Layout tests share their ordered rendering setup. Capture announcers share compatible fixtures while retaining scenario-specific player outcomes. The 31 edited scenario sequences match. |

Duplicated lines fall from 30,274 of 225,701 (13.41%) to 29,377 of 225,195 (13.05%).
Clone groups fall from 2,285 to 2,219. The scan reports zero new or
worsened findings and zero parse errors. All 77 affected case declarations and
1,435 discovered test names match. All 147 Service, 343 Forms, 636 MDA Contracts
and 347 Voice App tests pass.

### Sixty-second follow-up batch

The comparison base is `8855de2975e10c6f59dac08d60496ceae00b16cf`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-FORM-VOICE-COMMAND-PREFERENCE-ARRANGEMENTS` | Language, politeness, input-mode and barge-in cases share matching setup and trace expectations. The active settings, prompt results, request values, effect outcomes and case identities remain preserved. |
| T012 | `DUP-SPEECH-CAPTURE-ACTIVATION-AND-PLAYBACK-TEST-SETUP` | Capture tests share the recording and arming sequence and reuse PCM feeding. The recording arrangement owns the new capture dependencies. Ten comparisons retain original PCM sequences, arming, barge-in, disposal and exception behavior. |
| T012 | `DUP-FORM-STATUS-VISIBILITY-REPAIR-AND-CHOICE-ARRANGEMENTS` | The four suites reuse eligible status, visibility, repair and localization setup within their respective roles. All 153 input and output records match across 47 focused cases. |

Duplicated lines fall from 29,377 of 225,195 (13.05%) to 28,458 of 224,842
(12.66%). Clone groups fall from 2,219 to 2,163. The scan reports zero new or
worsened findings and zero parse errors. All 84 affected case declarations
and 7,046 discovered test names match. All 2,162 Speech Runtime and 4,912
Dialogs tests pass.

### Sixty-third follow-up batch

The comparison base is `1b37aa7556193491ad0f3abaddcbedfcb9e4c781`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-DEEPGRAM-RECOGNITION-REQUEST-KEYTERMS` | Live and recorded recognition share vocabulary and keyterm policy. SDK-specific request fields and the existing REST counters retain their behavior. The exact local matrix matches 18,074 results, including 11,240 serialized schemas. |
| T012 | `DUP-DATE-AND-TIME-ENTRY-EXAMPLE-COMPOSITION` | Date and time examples share language-prefix and template composition with their original phrases, prompt IDs and fallback order. All 1,758 original and candidate matrix records match. |
| T012 | `TEST-HOSTED-VOICE-CANCELLATION-TRACE-COVERAGE` | Three new cases assert correlated form cancellation, observation of a pending trace's successful result, and propagation of cancellation during wake inventory load. The isolated Release coverage run hits all 11 previously unhit lines. Exact hosted integration verification is pending. |

Duplicated lines fall from 28,458 of 224,842 (12.66%) to 28,316 of 224,903
(12.59%). Clone groups fall from 2,163 to 2,160. The scan reports zero new or
worsened findings and zero parse errors. All eight existing affected test
declarations and 7,404 discovered names match, with three added cases. All
202 Deepgram, 4,912 Dialogs, 2,164 Speech Runtime and 156 Behavior tests pass,
with one existing Behavior skip. The two scoped changed-line checks pass with
100% coverage for the three Deepgram files and 96.2% for the three prompt files.

### Sixty-fourth follow-up batch

The comparison base is `00eba271058b0945886e90756fa5bcc4439e4b33`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-LINKED-STREAM-READER-AND-CONTACT-TEST-DATA` | Runtime, Service and Web tests share a linked gRPC reader with explicit cancellation behavior. The 44 existing constructions preserve input order, cancellation, exception identity and current values. Voice App removes its unused copy. Contracts and Forms share contact-profile data while retaining each application ID, ordered fields and constraint. |
| T012 | `DUP-DIALOG-WORKFLOW-AND-FIELD-NAVIGATION-TEST-SETUP` | Accumulation, date entry, variable resolution and navigation suites reuse setup for matching cases. Original input, model, assertion and execution evidence matches across 59 affected case results. |
| T012 | `DUP-SELECTION-CAPTURE-CONFIRMATION-AND-LAUNCH-SETUP` | Selection tests reuse capture and recognition defaults, confirmation state and PCM fixtures. The 39 recorded setup rewrites replay exactly. Original traces, confidence, playback gates and assertions match across 75 cases. |

Duplicated lines fall from 28,316 of 224,903 (12.59%) to 27,553 of 224,605
(12.27%). Clone groups fall from 2,160 to 2,110. The scan reports zero new or
worsened findings and zero parse errors. All 171 affected declarations and
8,111 discovered names match. All 8,139 cases across Contracts, Forms, Service,
Web HostSupport, Voice App, Speech Runtime and Dialogs pass.

### Sixty-fifth follow-up batch

The comparison base is `10fdf6da456184417f763cf541e7ff10d4fab7fd`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-VOICE-RUNTIME-EFFECTS-AND-ONBOARDING-ARRANGEMENTS` | Runtime effect, settings, onboarding and catalog tests reuse matching dependencies and repeated inputs. All 40 affected declarations and the original arrangements and 45 scoped case outcomes match. |
| T012 | `DUP-POST-WAKE-FEEDBACK-AND-CONFIRMED-FIELD-ARRANGEMENTS` | Post-wake suites reuse the existing harness and preserve their catalog variants. Field completion tests share same-role advancing and closing setup. Original catalogs and behavior match across 21 affected cases. |
| T012 | `TEST-HOSTED-SELECTION-AND-IDLE-DEADLINE-COVERAGE` | A controlled UTC clock verifies the already-expired gRPC deadline with no second read. The caller cancellation test verifies token propagation, one start trace and no dispatch. The null clock test verifies constructor validation. Two isolated coverage reports hit all four previously unhit lines. Exact hosted verification is pending. |
| T012 | `TEST-HOSTED-VOICE-CANCELLATION-TRACE-COVERAGE` | Closed after PR #94 verified hits on all 11 previously unhit lines in [GitHub run 46504731304](https://github.com/sprechen-io/sprechen-io/actions/runs/46504731304). |

Duplicated lines fall from 27,553 of 224,605 (12.267%) to 26,927 of 224,445
(11.997%). Clone groups fall from 2,110 to 2,062. The scan reports zero new or
worsened findings and zero parse errors. All 65 affected existing declarations
and 7,352 discovered names match, with three added cases. All 149 Service,
2,165 Speech Runtime, 4,912 Dialogs and 156 Behavior tests pass, with one
existing Behavior skip. The Service-scoped check covers all changed lines and
branches in the gRPC audio input stream.

### Sixty-sixth follow-up batch

The comparison base is `e7ec3a9dba9effbc3dfdb103bfc1e46a2535dfee`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-FORM-DIALOG-SEQUENCE-SUBMISSION-AND-ACCEPTED-CUE-SETUP` | Multi-select, spoken sequences, submission and capture cue cases reuse matching dialog and recorder arrangements. All 149 focused cases pass on both builds, including 25 in edited classes. |
| T012 | `DUP-PARSED-COMMAND-DECISION-AND-TRANSCRIPT-INTERPRETATION-SETUP` | Decision and interpretation suites share compatible router, capture and scenario construction while preserving original inputs, conditions and assertions. All 81 focused cases pass on both builds. |
| T012 | `DUP-DEEPGRAM-ADAPTER-AND-STREAMING-TEST-SETUP` | Provider tests reuse equivalent request and lifetime arrangements within their roles. All 202 cases and the original mock inputs, assertion calls and discovery match. |
| T012 | `TEST-LATE-ASSISTANT-FAULT-AFTER-DISPOSAL-COVERAGE` | A controlled public lifecycle test releases an in-flight reducer after disposal begins. It verifies there is no fault log, dispatch or second cleanup and hits line 157 in the isolated report. The exact hosted coverage check is pending. |

Duplicated lines fall from 26,927 of 224,445 (11.997%) to 26,207 of 224,124
(11.693%). Clone groups fall from 2,062 to 2,004. The scan reports zero new or
worsened findings and zero parse errors. All 139 existing affected case
declarations and 7,251 discovered names match, with one added case. All
202 Deepgram, 2,166 Speech Runtime and 4,912 Dialogs tests pass.

### Sixty-seventh follow-up batch

The comparison base is `10cb9370259b759a2595c6357552b6604bf3ec9c`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-LEXICAL-WAKE-LISTENER-AND-STITCHING-ARRANGEMENTS` | Wake tests share recording sinks, the existing run guard, first-cycle inputs and setup workflow mocks. All 37 targeted cases retain their event, input, telemetry and outcome checks. |
| T012 | `DUP-FORM-OWNER-SUBMISSION-TERMINAL-AND-CANCEL-ARRANGEMENTS` | Form tests reuse matching validation, submission, cancel, signal and feedback arrangements. All 25 edited case inputs and assertion sequences match. |
| T012 | `DUP-VOICE-APP-CAPTURE-AND-AUDIO-SETTINGS-ARRANGEMENTS` | The capture and settings suites share existing mocks, renders, slider bounds and override fixtures. The 43 checked scenario definitions preserve inputs, waits, events and assertions. |

Duplicated lines fall from 26,207 of 224,124 (11.693%) to 25,540 of 223,969
(11.403%). Clone groups fall from 2,004 to 1,934. The scan reports zero new or
worsened findings and zero parse errors. The 107 affected declarations and
7,397 discovered names match. All 2,166 Speech Runtime, 4,912 Dialogs and
347 Voice App tests pass.

### Sixty-eighth follow-up batch

The comparison base is `2e3b2f7009b138efc33062441c5b7544cb0cff3f`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-REDUCER-STATE-AND-DIALOG-HOST-TEST-ARRANGEMENTS` | Share reducer, effect and host arrangements, retaining original sequencing, gating and disposal assertions. The same 76 cases pass on the original and candidate. |
| T012 | `DUP-MDA-LOCALIZATION-SETTINGS-AND-WAKE-PROFILE-TEST-ARRANGEMENTS` | Matching MDA fixtures retain locale fallback, override precedence and catalog validation data. All 22 edited cases and 59 assertions match. |
| T012 | `DUP-WEB-SPEECH-PROXY-TERMINAL-AND-CORRELATION-ARRANGEMENTS` | Proxy tests share call contexts, audio and stream arrangements. Original terminal, correlation, status and cancellation checks and all 97 cases match. |
| T012 | `DUP-FOCUSED-HELP-REPEAT-AVAILABILITY-AND-PROPOSAL-ARRANGEMENTS` | Dialog tests reuse compatible runtime, capture and telemetry fixtures with original language and outcome data. All 28 targeted cases match, and all 12 additional cases using the proposal fixture pass. |
| T012 | `TEST-RECOGNITION-WORKER-SHUTDOWN-COVERAGE` | A controlled client holds active work until shutdown cancellation is observed. The active and queued requests both cancel, and only one call starts. The isolated test hits lines 112 and 115. Exact hosted verification is pending. |
| T012 | `TEST-HOSTED-SELECTION-AND-IDLE-DEADLINE-COVERAGE` | Closed after the exact second attempt of [GitHub run 46507065568](https://github.com/sprechen-io/sprechen-io/actions/runs/46507065568/attempts/2) for PR #96 hit all four assigned lines. |
| T012 | `TEST-LATE-ASSISTANT-FAULT-AFTER-DISPOSAL-COVERAGE` | Closed after [GitHub run 46507623776](https://github.com/sprechen-io/sprechen-io/actions/runs/46507623776) for PR #97 hit the late-fault return at line 157. |

Duplicated lines fall from 25,540 of 223,969 (11.403%) to 24,937 of 223,780
(11.144%). Clone groups fall from 1,934 to 1,890. The scan reports zero new or
worsened findings and zero parse errors. The 118 existing affected declarations
and 7,821 discovered case names match, with one added case. All 7,888 cases
in Speech State, MDA Contracts, Web HostSupport, Dialogs and Speech Runtime pass.

### Sixty-ninth follow-up batch

The comparison base is `fa908afd6d10c247f380b26307102be5b24a17f4`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-MICROPHONE-CAPTURE-DRAIN-CALLBACK-AND-DEBOUNCE-ARRANGEMENTS` | Active capture and local microphone tests share matching fixtures, retaining PCM inputs, token and callback order, and teardown. All 23 edited cases and 26 existing fixture callers match. |
| T012 | `DUP-EVALUATION-TELEMETRY-CAPTURE-NAVIGATION-AND-TASK-SETUP` | Event tests reuse session and recording setup while preserving field, payload, event order and privacy checks. All 53 cases in the scoped suites match. |
| T012 | `DUP-DEEPGRAM-REGISTRATION-AND-PROVIDER-POLICY-TEST-SETUP` | Registration and policy tests share configuration data with the original DI descriptors, option errors, adapter resolution and lifetime. All 16 instrumented records match. |

Duplicated lines fall from 24,937 of 223,780 (11.144%) to 24,352 of 223,532
(10.894%). Clone groups fall from 1,890 to 1,838. The scan reports zero new or
worsened findings and zero parse errors. All 76 affected declarations and
7,253 discovered names match. All 202 Deepgram, 2,167 Speech Runtime and
4,912 Dialogs cases pass.

### Seventieth follow-up batch

The comparison base is `4cea75dfbe748062cbe1f73f885b5ea4a388053e`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-TTS-FIRST-PCM-AND-PLAYBACK-FAULT-ARRANGEMENTS` | Playback tests share matching PCM, cancellation and fault setup. All 24 edited declarations retain the original waits, provider calls, exceptions and disposal ordering, with all 43 focused and adjacent cases passing. |
| T012 | `DUP-DATE-CLOCK-TEACHING-AND-COMPONENT-TRANSCRIPT-ARRANGEMENTS` | Date and clock cases share teaching state and correctly localized snapshots. The 350 ordered observations match across 46 focused cases. |
| T012 | `DUP-FORMS-DIRECT-ENTRY-AND-CONTRACT-CLIENT-ARRANGEMENTS` | Use existing linked test data and matching client arrangements for Forms, Speech Runtime and Voice App. Exact source expansion matches contract data, client wiring, and UI registration. All cases in the three affected projects pass. |
| T012 | `TEST-RECOGNITION-WORKER-SHUTDOWN-COVERAGE` | Closed after [GitHub run 46510853937](https://github.com/sprechen-io/sprechen-io/actions/runs/46510853937) for PR #99 hit both recognition-worker shutdown catch lines. |

Duplicated lines fall from 24,352 of 223,532 (10.894%) to 23,959 of 223,307
(10.729%). Clone groups fall from 1,838 to 1,800. The scan reports zero new or
worsened findings and zero parse errors. All 84 affected declarations and
7,741 discovered names match. All 343 Forms, 2,167 Speech Runtime, 4,912 Dialogs
and 347 Voice App cases pass.

### Seventy-first follow-up batch

The comparison base is `dcbc1db56d9ed703915fa89d15a8b32e476fac98`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-SELECTION-CAPTURE-AND-CONFIRMATION-PROMPT-OWNERSHIP` | Both selection phases use the same capture preparation, failure dispatch and confirmation prompt handling. All 62 original and candidate observations match, including canceled input, prefetched capture, keyterms, validation and evidence trace order. |
| T012 | `DUP-RUNTIME-RECORDING-PLAYBACK-TEST-STATE` | Share playback recording state across microphone gate and earcon tests. Independent state, event order and recorded values match. |
| T012 | `DUP-FORM-RULE-COMPARISON-AND-NEGATION-ARRANGEMENTS` | Share setup for comparison, negation and cross-field catalog constraints while retaining operand order, type and messages. All 163 focused cases match. |
| T012 | `DUP-FORM-CAPTURE-RECOVERY-AND-INPUT-ROUTING-ARRANGEMENTS` | Share capture and scripted routing fixtures across seven form suites. All 120 focused cases pass with the original inputs and assertions. |
| T012 | `TEST-ACTIVE-SEGMENT-SLOT-CANCELLATION-COVERAGE` | Add a direct case for stale and current slots, current-slot clearing, and exact cancellation token propagation. The targeted lines are 37, 39 and 40, with hosted verification required for closure. |

Duplicated lines fall from 23,959 of 223,307 (10.729%) to 23,367 of 223,118
(10.473%). Clone groups fall from 1,800 to 1,761. The scan reports zero new or
worsened findings and zero parse errors. All 81 affected declarations and
7,051 discovered names match, with one added capture cancellation case. All
2,168 Speech Runtime and 4,912 Dialogs tests pass. The scoped Speech Runtime
coverage gate passes at 91.1% changed-line coverage and 64.2% changed-branch
coverage. The new isolated test reaches all three active slot lines.

### Seventy-second follow-up batch

The comparison base is `191204a2d493c315fe89401a1a6257a475b147dc`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-MDA-COMPOSER-SCHEMA-AND-EXAMPLE-TEST-ARRANGEMENTS` | Share schema composition and example mutation setup. All 160 cases and source-expanded inputs and assertions match, including all-of and reference handling. |
| T012 | `DUP-PCM-SEGMENTER-ONSET-PLAYBACK-AND-COMPLETION-ARRANGEMENTS` | Reuse PCM setup for utterance startup, playback and terminal limits. The original source expansion matches all 20 targeted cases and 95 assertions. |
| T012 | `DUP-FORM-NAVIGATION-AND-SILENT-TRANSITION-ARRANGEMENTS` | Share compatible next/back command and silent transition fixtures. The 22 focused cases preserve cursor, prompt, telemetry and input state. |
| T012 | `DUP-PREFERENCE-CHANGE-EFFECT-FAILURE-REPORTING` | Both preference effects use the same failure reporting sequence. Language and politeness retain their respective failure code, trace scope, message and dispatcher behavior. |
| T012 | `TEST-ACTIVE-SEGMENT-SLOT-CANCELLATION-COVERAGE` | Closed after [GitHub run 46515516632](https://github.com/sprechen-io/sprechen-io/actions/runs/46515516632) for PR #102 hit lines 37, 39 and 40. |

Duplicated lines fall from 23,367 of 223,118 (10.473%) to 22,995 of 222,964
(10.313%). Clone groups fall from 1,761 to 1,743. The scan reports zero new or
worsened findings and zero parse errors. All 68 affected declarations and
7,212 discovered names match. All 160 Composer, 2,168 Speech Runtime and
4,912 Dialogs tests pass. The original and candidate preference effects
produce 45 identical route records. The scoped release checks cover every
changed executable line. This diff has no applicable changed branches.

### Seventy-third follow-up batch

The comparison base is `8cbada36194de8e137075a353df73090a6d98187`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-FORM-CONSTRAINT-PREFLIGHT-SOURCE-ENUMERATION` | Identity, reference and target validation share source enumeration with the original order and path. Three regression cases exercise valid targets, optional and invalid metadata, and ordered mixed-source diagnostics. Original and candidate diagnostics match byte for byte. |
| T012 | `DUP-FORM-READBACK-AND-TRANSCRIPT-TURN-ARRANGEMENTS` | Share snapshot and form-turn setup across readback, bare anchors, additional field proposals and transcript interpretation. All 99 focused cases match. |
| T012 | `DUP-SPEECH-STREAMING-CLIENT-TRANSPORT-ARRANGEMENTS` | Reuse typed speech request and response setup. Preserve unary and streaming paths, headers, trailers, audio content and cancellation behavior. |
| T012 | `DUP-LOCAL-CAPTURE-CHUNK-PATH-AND-LIFECYCLE-ARRANGEMENTS` | Share local recorder and lifecycle arrangements for chunk allocation, disposal and terminal release, with the original queue, timing, stop and error checks. |
| T012 | `DUP-LOCALIZED-FORMS-CATALOG-TRANSCRIPT-THEORY-DATA` | Reuse a locale-grouped test row projection. All 13 intent, 15 phase-invalid and 35 executable entry rows retain their values and order. |

Duplicated lines fall from 22,995 of 222,964 (10.313%) to 22,394 of 222,802
(10.051%). Clone groups fall from 1,743 to 1,695. The scan reports zero new or
worsened findings and zero parse errors. All 38 affected declarations and
7,650 discovered names match, with three added MDA cases. All 639 MDA
Contracts, 2,168 Speech Runtime and 4,912 Dialogs tests pass. The scoped
release coverage check measures 100% on changed MDA lines and branches.

### Seventy-fourth follow-up batch

The comparison base is `a23eca64b58f862194207ac5e0876eb4961de3fe`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-CAPTURE-TERMINAL-SLOT-COMPLETION-OWNERSHIP` | Both slot owners share terminal completion. Continuous capture still faults on pause, segment capture still cancels with the supplied token, and drain returns exact buffered audio. The tests verify first terminal wins, callback ordering, and stale and replacement slots. The original pause test keeps its discovery identity. |
| T012 | `DUP-ACCUMULATION-WORKFLOW-GLOBAL-COMMAND-RESOLUTION` | Share global command parsing and isolated-command detection for digit, set and spelling workflows. Local routing, fallback outputs and the existing per-mode mappings remain distinct. |
| T012 | `DUP-FORMS-ACCEPTED-EVENT-AND-STUDY-LINK-ARRANGEMENTS` | Share accepted-event telemetry and Forms test arrangements. Exact evaluation data and study routes remain covered. |
| T012 | `DUP-BEHAVIOR-CATALOG-AND-FORM-SELECTION-FIXTURES` | Share compatible catalog data and spoken prompt setup across selection, ambiguity and post-wake scenarios. The original language, options and recorded behavior match. |

Duplicated lines fall from 22,394 of 222,802 (10.051%) to 21,887 of 222,609
(9.832%). Clone groups fall from 1,695 to 1,664. The scan reports zero new or
worsened findings and zero parse errors. All 97 existing affected declarations
and 7,552 discovered names match, with six additional capture cases. In the
four affected projects, 7,585 tests pass and one pre-existing skip remains.
Scoped changed-line coverage is 100% in both production areas. Changed-branch
coverage is 95.8% in capture completion and 100% in command resolution. The
existing active segment cancellation case still reaches the relocated lines.

### Seventy-fifth follow-up batch

The comparison base is `9f6d6290117b5f95e954dd3a0c60b750e1c817d9`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-SELECTION-LAUNCH-OWNER-AND-CANDIDATE-MATCHING-FIXTURES` | Share selection launch, candidate and owner closure setup. Preserve independent lifetimes, observed candidates, transcript inputs and terminal assertions. |
| T012 | `DUP-WAKE-EFFECT-AND-CONTINUOUS-CAPTURE-SESSION-FIXTURES` | Reuse wake capture scripting and common segmented stream setup. The original source expansion matches 27 cases, including end-of-stream, dispatch and recovery conditions. |
| T012 | `DUP-FORM-RULE-PRESENCE-AND-DISCOVERY-REPEAT-FIXTURES` | Reuse typed form rule setup and scenario data for discovery and repeat. Preserve missing-value semantics, affected field identity, help and readback assertions. |
| T012 | `DUP-CAPTURE-SURFACE-LIFECYCLE-AND-BROWSER-TRACE-FIXTURES` | Share compatible capture surface and browser trace test setup. Preserve startup, warmup and press ordering, JS calls and distinct trace data. |

Duplicated lines fall from 21,887 of 222,609 (9.832%) to 21,435 of 222,483
(9.634%). Clone groups fall from 1,664 to 1,621. The scan reports zero new or
worsened findings and zero parse errors. All 99 affected declarations and
7,058 discovered case names match. All 2,174 Speech Runtime and 4,912
Dialogs tests pass.

### Seventy-sixth follow-up batch

The comparison base is `a97de4e5804d56ede604b80e303b2d98705a1780`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-FORM-FIELD-INTERACTION-AND-LITERAL-TRANSCRIPT-FIXTURES` | Share form field and transcript test context. Preserve exact routing, capture policy, prompt identity, telemetry and input mode assertions. |
| T012 | `DUP-SPEECH-ASSISTANT-REDUCER-LIFECYCLE-AND-WAKE-STATE-FIXTURES` | Reuse reducer input and state creation for lifecycle, arming and wake transitions while preserving their independent event sequences. |
| T012 | `DUP-MDA-PREFLIGHT-PROJECTION-AND-LOCALIZATION-FIXTURES` | Share preflight contract data and localized text test setup with the original field, path, language and diagnostic inputs. |
| T012 | `DUP-CATALOG-PROMPT-INVENTORY-SEARCH-AND-CONFIRMATION-FIXTURES` | Reuse prompt test data across catalog search, inventory and confirmation. Each confirmation theory keeps all ten exact locale and register rows in order. |

Duplicated lines fall from 21,435 of 222,483 (9.634%) to 21,172 of 222,378
(9.521%). Clone groups fall from 1,621 to 1,602. The scan reports zero new or
worsened findings and zero parse errors. All 86 affected declarations and
5,493 discovered case names retain their cases. All 639 MDA Contracts and
4,912 Dialogs tests pass.

### Seventy-seventh follow-up batch

The comparison base is `70b65aa7344d963e02c03aa8f0214c9b06fc998d`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-SPELLING-AND-CHARACTER-WORKFLOW-TEST-ARRANGEMENTS` | Share scripted input and typed C# test setup for spelling, digit and set branches while preserving the original data and independent workflow decisions. |
| T012 | `DUP-FORM-OWNER-NAVIGATION-AND-SELECTION-VALUE-TEST-ARRANGEMENTS` | Reuse form owner, navigation, value and selection test setup while retaining field identities, action order, and all navigation and value assertions. |
| T012 | `DUP-SELECTION-AND-CATALOG-RUNTIME-EFFECT-TEST-ARRANGEMENTS` | Share compatible selection and catalog launch setups while retaining request, delivery, cancellation and trace evidence. |
| T012 | `DUP-ACTIVE-SEGMENT-COORDINATOR-AND-WAKE-MICROPHONE-FIXTURES` | Share segment setup and microphone wake scenarios with the original input, scheduling, turn and outcome checks. |
| T012 | `TEST-EVALUATION-TASK-OWNER-FAILURE-COVERAGE` | A controlled task-end retry exception proves lease ordering, final fault identity, persisted-event quarantine and the error log. The local isolated case reaches all seven target lines. Hosted verification is required before this item closes. |

Duplicated lines fall from 21,172 of 222,378 (9.521%) to 20,605 of 222,107
(9.277%). Clone groups fall from 1,602 to 1,551. The scan reports zero new or
worsened findings and zero parse errors. All 98 previous affected declarations
and 7,058 discovered case names match, with one added outbox case. All 2,174
Speech Runtime and 4,913 Dialogs tests pass.

### Seventy-eighth follow-up batch

The comparison base is `fb399423f9e5668b459f28ee0c7365152c53afcc`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-BROWSER-SPEECH-TRACE-CASE-ARRANGEMENTS` | Browser trace suites share strict console, structured logging and cancellation setup. All original trace cases remain. The exact full scan finds zero matched lines between the two files, down from 114. |
| T012 | `DUP-FORM-LANGUAGE-AND-POLITENESS-HANDLER-TEST-CONTEXT` | Share form preference test context and the exact existing speech and telemetry expectations. Keep test locale, prompt, routing and state observations. |
| T012 | `DUP-SHORT-FORM-AND-CONTEXT-LOADER-TEST-CONTRACT-FIXTURES` | Reuse short form, field, navigation and catalog contract construction. The compiled model and wire snapshots match byte for byte. |
| T012 | `DUP-VOICE-DIALOG-EFFECT-FAILURE-REPORTING` | Use the existing ordered debug log, error trace and failure signal for all five dialogue effects. Preserve scope, failure identity, cancellation and result dispatch. All 70 ordered effect observations match. |
| T012 | `TEST-EVALUATION-TASK-OWNER-FAILURE-COVERAGE` | The unchanged exception handler is covered on all seven previously intermittent lines by the stable new test in [GitHub run 46525909944](https://github.com/sprechen-io/sprechen-io/actions/runs/46525909944). |

Duplicated lines fall from 20,605 of 222,107
(9.277%) to 20,299 of 221,913
(9.147%). Clone groups fall from 1,551 to 1,527.
The 28 inherited findings remain. The scan has zero new or worsened findings
and zero parse errors. All 26 affected declarations and 7,059
discovered case names match. All 2,174 Speech Runtime and 4,913 Dialogs tests
pass. The focused run passes all 17 effect cases.

### Seventy-ninth follow-up batch

The comparison base is `8e9d659ab4f1d889fd683e7845217e231155c92f`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-SPEECH-CAPTURE-CLIENT-OPERATION-TEST-ARRANGEMENTS` | Share capture client and recovery test registration while preserving lifecycle, cancellation and pending operation outcomes. |
| T012 | `DUP-FORM-MULTISELECT-CONSTRAINT-RETRY-AND-SUBMISSION-ARRANGEMENTS` | Reuse form values, timed contract execution and telemetry expectations. Keep the existing session fixture boundary and the original submission, retry and confidence inputs. |
| T012 | `DUP-FORM-STATUS-PROMPT-AND-HELP-ARRANGEMENTS` | Share typed status, field help and shared variable prompt setup. Preserve localized prompts, help order, identities and existing assertions. |
| T012 | `DUP-ASSISTANT-FEEDBACK-INVARIANT-AND-FORM-SURFACE-FIXTURES` | Reuse test-specific feedback waits, form rendering, event registration and runtime cue setup while preserving recording order and visible state. |
| T012 | `DUP-RUNTIME-PLAYBACK-ACTIVITY-OWNERSHIP` | Earcon and text-to-speech state share playback counts, completion timestamps and cooldown queries. Two new cases exercise the distinct clock and idle-waiter ordering behavior. |

Duplicated lines fall from 20,299 of 221,913
(9.147%) to 19,835 of 221,720
(8.946%). Clone groups fall from 1,527 to 1,500.
The 28 inherited findings remain. The scan has zero new or worsened findings
and zero parse errors. All 105 previous affected declarations and 7,563
discovered case names match, with two new playback cases. All 7,592 tests pass
across Speech Runtime, Dialogs, Voice App and Behavior. The existing Behavior
skip remains.

### Eightieth follow-up batch

The comparison base is `1585c994e82df5fed59885fc64c71263d71d17db`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-FORM-CHOICE-PARSER-AND-SELECTION-CANDIDATE-ARRANGEMENTS` | Share choice inventories, parsing and matching assertions while retaining every locale, input and ranked candidate. |
| T012 | `DUP-FORM-CLOCK-AND-DATE-TEACHING-ARRANGEMENTS` | Share the teaching session and controlled time setup. Preserve localized examples, state transitions and prompts. |
| T012 | `DUP-MDA-VOICE-INTERFACE-PREFLIGHT-AND-CATALOG-ARRANGEMENTS` | Reuse contract records and catalog load setup while preserving the original validation inputs and exact diagnostic paths. |
| T012 | `DUP-SPEECH-GRPC-ENDPOINT-REQUEST-OWNERSHIP` | Share argument guards, audio stream setup and provider error translation. New tests verify argument order, cancelled exception identity and rate-limited provider results, including the transcript stream. |

Duplicated lines fall from 19,835 of 221,720
(8.946%) to 19,560 of 221,758
(8.820%). Clone groups fall from 1,500 to 1,485.
The 28 inherited findings remain. The scan has zero new or worsened findings
and zero parse errors. All 89 previous affected declarations and 5,654
original discovered cases remain. Eight new service cases bring the normal
affected suites to 5,720 passes. The matched production scope has 100%
changed-line and changed-branch coverage.

### Eighty-first follow-up batch

The comparison base is `5217ef9ca070a6fe019b139a479c5ceee2e83d71`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-PARSED-BRANCH-AND-TRANSCRIPT-TEST-ARRANGEMENTS` | Share form contracts, transcript and command route setup. Preserve original utterances, route decisions, flags, feedback, and exact emitted-event checks. |
| T012 | `DUP-CAPTURE-RECOVERY-AND-SELECTION-ROUTE-TEST-ARRANGEMENTS` | Reuse form recovery and privacy capture inputs and selection route setup while preserving the original state changes and retry decisions. |
| T012 | `DUP-CHARACTER-AND-DATE-WORKFLOW-DRIVER-TEST-ARRANGEMENTS` | Share recorded listening turns and strategy fixtures while retaining every command, transcript, cancellation and workflow result. |
| T012 | `DUP-WEB-DIAGNOSTIC-FIELDS-AND-CACHE-TEST-ARRANGEMENTS` | Reuse exact diagnostic field and cache boundary assertions while preserving route, headers and cache expiration behavior. |
| T012 | `TEST-ACTIVE-CAPTURE-REGISTERED-CALLER-CANCELLATION-COVERAGE` | [PR #109](https://github.com/sprechen-io/sprechen-io/pull/109) missed three unchanged cancellation lines on the first attempt and recovered them on the second. The new normal-entry test waits for callback registration, verifies caller identity and slot release, and completes a subsequent capture. Its isolated coverage reaches all three lines. The test fails when the registered callback is disabled. |
| T012 | `TEST-TELEMETRY-DURABLE-FOCUS-ACK-WALL-CLOCK` | Replace polling for a persisted focus acknowledgement with a post-write notification in the test fixture. Keep the five-second budget and every corruption assertion. The original isolated timeout did not recur on replay. The deliberately missing acknowledgement still triggers the deadline. |

Duplicated lines fall from 19,560 of 221,758
(8.820%) to 18,732 of 221,474
(8.458%). Clone groups fall from 1,485 to 1,429.
The 28 inherited findings remain. The scan has zero new or worsened findings
and zero parse errors. All 204 previous affected declarations and 7,158
discovered case names match, with one new registered caller cancellation
case. All 2,177 Speech Runtime, 4,913 Dialogs and 97 Web HostSupport tests pass.

### Eighty-second follow-up batch

The comparison base is `916f3b8ad74cf4c36fb5ecd5ae0d006fbc12ec16`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-CAPTURE-DIAGNOSTICS-AND-ACQUISITION-TEST-CONTEXT` | Reuse diagnostic records, acquisition transitions and amplitude threshold cases while preserving each original outcome, call order and signal. |
| T012 | `DUP-FORM-RUNTIME-OWNER-AND-SILENT-TRANSCRIPT-TEST-CONTEXT` | Reuse target, input and owner fixtures with the same validation, precedence, visibility and confidence assertions. |
| T012 | `DUP-FORMS-NAVIGATION-AND-CATALOG-CLIENT-ARRANGEMENTS` | Share form page and typed catalog client setup while preserving form paths, inputs, request handling and route assertions. |
| T012 | `DUP-VOICE-WEB-LANGUAGE-TESTER-AND-SETTINGS-ARRANGEMENTS` | Share speech language-test component and settings configuration while retaining the original displayed state, speech outcomes and event assertions. |

Duplicated lines fall from 18,732 of 221,474
(8.458%) to 18,328 of 221,353
(8.280%). Clone groups fall from 1,429 to 1,398.
The 28 inherited findings remain. The scan has zero new or worsened findings
and zero parse errors. All 127 affected declarations and 7,881 discovered
cases remain. All 7,909 affected tests pass across Speech Runtime, Dialogs,
Forms, Contracts and Voice App.

### Eighty-third follow-up batch

The comparison base is `5c68dcc984a5a31f724fb8a3085c0eace9e68320`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-SHARED-BROWSER-JAVASCRIPT-FAKE-RESULT-OWNERSHIP` | Share configured JS result validation and retrieval. The existing fakes preserve their calling and exception behavior. |
| T012 | `DUP-SHARED-VOICE-ACTIVATION-AND-LANGUAGE-SETTINGS-DOUBLES` | Reuse the existing test project boundary for in-memory settings. Test callers retain the same event, storage and default contracts. |
| T012 | `DUP-LOCALIZED-DATE-AND-NUMBER-PARSER-OWNERSHIP` | Share date normalization and validation and the number lexicon lookup. Independent grammar and locale inputs keep their original interpretation. All 318 focused cases, including 29 added boundary examples, agree between original and candidate production. |
| T012 | `DUP-SELECTION-CONFIRMATION-AND-DIALOG-ROUTE-TEST-FIXTURES` | Share test fixtures for route, no-input and confirmation transition scenarios while preserving each original outcome, budget and asserted event. |

Duplicated lines fall from 18,328 of 221,353
(8.280%) to 17,866 of 221,209
(8.077%). Clone groups fall from 1,398 to 1,375.
The 28 inherited findings remain. The scan has zero new or worsened findings
and zero parse errors. All 52 previous affected declarations and 7,566
original discovered cases remain. With 29 additional parser cases, all 7,622
affected tests pass and the existing Behavior skip remains. The local
changed parser scope covers 96.9% of changed lines and 91.4% of
changed branches.

### Eighty-fourth follow-up batch

The comparison base is `9744f3777b71ee35c658852692e7122b7f288499`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-FORM-MULTISELECT-SCENARIO-SEQUENCE-ARRANGEMENTS` | Reuse input sequences and discovery steps while preserving all options, order, confidence and outcome checks. |
| T012 | `DUP-SPEECH-WAKE-ONSET-AND-MISS-TEST-ARRANGEMENTS` | Use the existing wake recorder for event collection and share wake cue, input and stitching fixtures. Retain the original timing, dispatch, prompt, telemetry and cleanup assertions. |
| T012 | `DUP-EVALUATION-TELEMETRY-COMMAND-AND-RECOGNITION-TEST-FIXTURES` | Share telemetry session and payload arrangement while preserving the original event sequence, data and privacy checks. |
| T012 | `DUP-SPEECH-PLAYBACK-MODE-AND-FIRST-PCM-TEST-ARRANGEMENTS` | Reuse playback, speech-capture and first-frame setup while keeping all original synchronization, time bounds, inputs and assertions. |
| T012 | `TEST-WAKE-ACOUSTIC-REGISTERED-CALLER-CANCELLATION-COVERAGE` | Add a test that waits for scorer entry, cancels the caller and checks the original token and absence of fallback or detection. The isolated test hits both historical lines. Separate mutants fail when cancellation is swallowed or classified as detector failure. |

Duplicated lines fall from 17,866 of 221,209
(8.077%) to 17,431 of 221,111
(7.883%). Clone groups fall from 1,375 to 1,335.
The 28 inherited findings remain. The scan has zero new or worsened findings
and zero parse errors. All 96 previous affected declarations and 7,091
original discoveries remain plus one acoustic cancellation case. All 2,178
Speech Runtime and 4,942 Dialogs tests pass.

### Eighty-fifth follow-up batch

The comparison base is `2f1df82b5b497a45947b17ab081e48abb6140811`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-FORMS-CATALOG-INTENT-AND-SEARCH-TEST-CONFIGURATION` | Share catalog intent, search and application selection setup and reuse the same launching handler fixture. Retain the original catalog data, ambiguity cases, resolution and prompt assertions. |
| T012 | `DUP-FORM-RULE-DATE-AND-NUMERIC-BOUNDS-TEST-OWNERSHIP` | Reuse form boundary setup across date, length, numeric, comparison and pattern cases. Keep the original bounds, data, error and result checks. |
| T012 | `DUP-FORM-SENSITIVE-READBACK-AND-CONFIRMATION-TEST-ARRANGEMENTS` | Share sensitive field and confirmation test speech setup with the same consent, privacy and prompt assertions. |
| T012 | `DUP-DEEPGRAM-SPEAK-CLEANUP-AND-CONNECTION-TEST-ARRANGEMENTS` | Share the fake speak connection, playback and disposal setup while preserving exact callback, cancellation and ownership checks. |

Duplicated lines fall from 17,431 of 221,111
(7.883%) to 16,973 of 220,923
(7.683%). Clone groups fall from 1,335 to 1,296.
The 28 inherited findings remain. The scan has zero new or worsened findings
and zero parse errors. All 93 affected declarations and 7,451 discovered
case names remain. All 7,478 affected tests pass with one existing Behavior
skip.

### Eighty-sixth follow-up batch

The comparison base is `a68b4eee9782917c58f4983f3334572a3e653215`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-FORM-SURFACE-LOCALIZED-PROJECTION-OWNERSHIP` | Share localized form text resolution and validation for accessible fields and group metadata. Keep validation order, fallback, trimming, field/group identities and output. Three additional cases exercise the original contracts at their integration points. |
| T012 | `DUP-SELECTION-CONFIRMATION-STATE-UPDATE-OWNERSHIP` | Use one evaluator for both follow-up stages. Preserve current stage, retained candidate, revision, confidence and budget behavior. Five new assertions strengthen the existing retry theory. |
| T012 | `DUP-FORM-INPUT-ACCEPTED-CUE-AND-VOICE-INTERACTION-FIXTURES` | Share cue, literal input, relisten and pause/editing arrangements. Keep signal order, original timings and every outcome assertion. |
| T012 | `DUP-LANGUAGE-CHANGE-CANDIDATE-NORMALIZATION-OWNERSHIP` | Retain separate leading, trailing and politeness vocabularies. The matches cover data declarations whose membership serves different positional rules. The isolated review confirmed the policy in 74 scoped cases and 18,188 argument observations across four cultures. The vocabulary source stays in the full measurement. |

Duplicated lines fall from 16,973 of 220,923
(7.683%) to 16,727 of 220,890
(7.573%). Clone groups fall from 1,296 to 1,282.
The 28 inherited findings remain. The scan has zero new or worsened findings
and zero parse errors. All 63 previous affected declarations and 7,221
original discovered cases remain with three new Contracts cases. All 7,252
affected tests pass. The scoped projection covers 100%
of changed lines and 94.4% of changed branches. The
scoped selection run covers 100% of changed lines with
no applicable changed-branch obligation.

### Eighty-seventh follow-up batch

The comparison base is `b8893829ad653e84a4382943fd05a5bda85977e7`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-SHARED-STRUCTURED-TEST-LOGGER-OWNERSHIP` | Share structured property extraction and use the existing ordered logger in Voice App tests. Preserve event IDs, exceptions, typed properties, encounter order and snapshots. |
| T012 | `DUP-DIALOG-ACCUMULATION-INPUT-REJECTION-FLOW-OWNERSHIP` | Each digits or set strategy reports rejection through one path. Four cases check that an unrecognized prefixed command skips value parsing, plain rejected input uses the mode-specific parser, each path sends one repair, and later valid input completes normally. The revised tests keep those assertions outside the setup fixture. |
| T012 | `DUP-SPEECH-ASSISTANT-WORKFLOW-SELECTION-AND-FEEDBACK-TEST-FIXTURES` | Reuse setup for the catalog, dialog context, host startup, language selection and ordered waits. Keep each workflow's speech script and observed behavior. |
| T012 | `DUP-MDA-PREFLIGHT-CONSTRAINT-SCOPE-AND-NEGATIVE-TEST-FIXTURES` | Reuse input construction for supported and rejected constraint shapes. Keep original constraint scope, field values and failure assertions. |

Duplicated lines fall from 16,727 of 220,890
(7.573%) to 16,574 of 220,794
(7.507%). Clone groups fall from 1,282 to 1,273.
The 28 inherited findings remain. The scan has zero new or worsened findings
and zero parse errors. All 40 previous affected declarations and 8,197
original discovered cases remain with four new behavioral rows. All 8,266
executed tests pass with one existing skip. The two changed accumulation
strategies have 100% scoped coverage of changed lines and branches.

### Eighty-eighth follow-up batch

The comparison base is `60b2ef519afb3fb1ff925e4135cd55fb03f8d7d4`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-SPEECH-COMMAND-HANDLER-TEST-FIXTURE-OWNERSHIP` | Reuse the strict conversational test provider, stream fixtures and audio-chunk input. Preserve each handler's invocation, error and result assertions. |
| T012 | `DUP-FORM-NAVIGATION-COMMAND-AND-STATUS-SNAPSHOT-TEST-ARRANGEMENTS` | Share navigation command execution and focus assertions, then reuse status snapshot and field fixtures. Preserve command direction, current field, event order and status assertions. |
| T012 | `DUP-BEHAVIOR-USER-LANGUAGE-STATE-OWNERSHIP` | Retain separate state implementations. The evaluated Behavior test graph uses the language state contract without client infrastructure. Substituting the production implementation would introduce that infrastructure. The scoped comparison passed 156 Behavior cases and five language state cases, with one pre-existing Behavior skip. |
| T012 | `DUP-COMPOSER-ROOT-CATALOG-AND-GENERATION-TEST-ARRANGEMENTS` | Preserve ordered root metadata and generator overrides that define distinct catalog values. The alternate loader and test setup left the absolute duplicated line count unchanged. The review compared 21 loader observations and 41 generated files. All reviewed files remain in the full scan. |

Duplicated lines fall from 16,574 of 220,794
(7.507%) to 16,188 of 220,717
(7.334%). Clone groups fall from 1,273 to 1,242.
The 28 inherited findings remain. The scan has zero new or worsened findings
and zero parse errors. All 82 previous affected declarations and
4,942 original discovered cases remain. All 4,962 affected tests pass.

### Eighty-ninth follow-up batch

The comparison base is `5f2fb9242aeee7fb877ef01b0a9262823f0ed582`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-VOICE-AUDIO-AND-EARCON-CONTROL-TEST-ARRANGEMENTS` | Share render, control lookup and slider event arrangements. Preserve storage values, defaults, capture and playback settings, and every original UI assertion. |
| T012 | `DUP-FORM-GROUP-STATUS-AND-READBACK-TEST-ARRANGEMENTS` | Share group status and confirmed-field progress test inputs. Preserve localization, active fields, completed steps and all output comparisons. |
| T012 | `DUP-FORM-SESSION-RESTORE-AND-SELECTION-TEST-ARRANGEMENTS` | Share teaching session setup, telemetry and session state. The reducer setup owns paused voice-command state and retains the original inputs, recorded actions and assertions. |
| T012 | `DUP-WAKE-SETUP-RESOURCE-AND-INVENTORY-TEST-ARRANGEMENTS` | Share acoustic detector profiles and setup state while preserving provider calls, inventory ordering, timeout policy, and cancellation behavior. |

Duplicated lines fall from 16,188 of 220,717
(7.334%) to 15,790 of 220,607
(7.158%). Clone groups fall from 1,242 to 1,197.
The 28 inherited findings remain. The scan has zero new or worsened findings
and zero parse errors. All 123 previous affected declarations and
7,600 original discovered cases remain. All 7,627 executed affected tests pass
with one existing skip.

### Ninetieth follow-up batch

The comparison base is `2c76edc6c2b60106e3bf9345cd6d9b22d5531260`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-REDUCER-LIFECYCLE-WAKE-TRANSITION-TEST-FIXTURES` | Share wake event construction, expected effect checks and state fixtures. Preserve transition order, timing, distinct wake events and repeated-event assertions. |
| T012 | `DUP-FORM-FIELD-EDITING-AND-CONFIDENCE-TEST-FIXTURES` | Share typed edit, field and prompt fixtures and configure telemetry through the existing confidence setup. Keep each field ID, value, confidence rule and assertion. |
| T012 | `DUP-RECOGNITION-CAPTURE-PLAYBACK-LIFECYCLE-TEST-FIXTURES` | Reuse setup for capture surfaces, local sessions, recognition workers and playback lifecycle scenarios. Preserve asynchronous coordination, inputs, timeouts and assertions. |
| T012 | `DUP-FORM-TURN-FEEDBACK-BEHAVIOR-AND-CATALOG-FIXTURES` | Reuse catalog interaction and turn feedback arrangements. Keep response delays, German formal language setup shared with the existing form-selection case, retained dialog routes and all asserted outcomes. |

Duplicated lines fall from 15,790 of 220,607
(7.158%) to 15,470 of 220,575
(7.013%). Clone groups fall from 1,197 to 1,157.
The 28 inherited findings remain. The scan has zero new or worsened findings
and zero parse errors. All 91 previous affected declarations and
7,253 original discovered cases remain. All 7,280 executed affected tests pass
with one existing skip.

### Ninety-first follow-up batch

The comparison base is `100d99305140c8516c7f58fda2c52585e53a1c1f`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-FORM-CAPTURE-RETRY-AND-FIELD-ERROR-TEST-FIXTURES` | Share scripted capture, retry, and speech-service arrangements. Keep confidence values, initial field state, transcript attempts and all assertions. |
| T012 | `DUP-DIALOGS-ACCUMULATION-DRIVER-AND-FIELD-HELP-TEST-FIXTURES` | Share character accumulation driver inputs and the existing field-help fixture. Preserve mode-specific progress, teaching inputs, output and assertions. |
| T012 | `DUP-FORMS-PAGE-NAVIGATION-AND-HOST-CLIENT-TEST-FIXTURES` | Share page state, fixture documents, host settings and navigation query setup. Preserve redirects, route content, fallback and query assertions. |
| T012 | `DUP-DEEPGRAM-ADAPTER-AND-SCHEMA-TEST-FIXTURES` | Reuse adapter setup and pending socket behavior in the tests. Keep each recognition, playback, timeout and cancellation outcome. |

Duplicated lines fall from 15,470 of 220,575
(7.013%) to 15,082 of 220,560
(6.838%). Clone groups fall from 1,157 to 1,130.
The 28 inherited findings remain. The scan has zero new or worsened findings
and zero parse errors. All 143 previous affected declarations and
7,641 original discovered cases remain. All 7,669 affected tests pass.

### Ninety-second follow-up batch

The comparison base is `13f0a566be1d23fa531b9addc71783ee79712954`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-VOICE-PREFERENCE-EFFECT-PERSISTENCE-OWNERSHIP` | Share preference persistence, trace order, and terminal failure handling. Keep language and politeness validation, messages and events specific to the preference. |
| T012 | `TEST-VOICE-PREFERENCE-CALLER-AND-FOREIGN-CANCELLATION-COVERAGE` | The initial Runtime scoped report measured 97.5% changed lines and 50% changed branches. Four tracked cases exercise requested cancellation and independent persistence cancellation for both preferences. They verify the original caller token and the absence of terminal failure on requested cancellation, and verify one failure signal and dispatch on independent cancellation. Two more rows reject missing persisted selections and verify the supplied correlation on both traces. |
| T012 | `DUP-CATALOG-SELECTION-CAPTURE-AND-SESSION-ENTRY-TEST-FIXTURES` | Share catalog, selection, and session-entry test preparations. Preserve the scripted capture, original deadlines and state assertions. |
| T012 | `DUP-FORM-RULES-AND-CONSTRAINED-CHOICE-TEST-FIXTURES` | Share typed form rule test expressions and choice arrangements. Keep each operator, operand value, field state and assertion. |
| T012 | `DUP-CONTRACTS-CATALOG-AND-FORM-REFERENCE-CLIENT-TEST-FIXTURES` | Share catalog and client test inputs. Keep the existing Forms scenario scope while reusing the existing typed client fixture for lifecycle and resolution. |

Duplicated lines fall from 15,082 of 220,560
(6.838%) to 14,836 of 220,388
(6.732%). Clone groups fall from 1,130 to 1,115.
The 28 inherited findings remain. The scan has zero new or worsened findings
and zero parse errors. All 170 previous affected declarations and
7,728 original discovered cases remain with four cancellation and two
persistence-validation rows. All 7,761 executed affected tests pass with one existing skip. The production
preference scope covers 100% of changed lines and
100% of changed branches.

### Ninety-third follow-up batch

The comparison base is `d8f220e9e6281016dcde0a2441e08216e746c5ee`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-FORM-PROMPT-COMPOSITION-OWNERSHIP` | Share indexed status-group prompt composition. Scoped and differential tests preserve exact wording, locale, group order, shape and output. |
| T012 | `DUP-WEB-DIAGNOSTIC-ROUTING-AND-RESPONSE-HEADERS-OWNERSHIP` | Share internal HTML request detection and header registration. Keep both middleware entry points, their respective response values and downstream behavior. The diagnostic endpoints already share routing and projection. The original two cache cases remain and six new rows verify both policies. |
| T012 | `DUP-DIALOG-SILENT-INPUT-AND-COMMAND-EXECUTION-FIXTURES` | Reuse form action, silent input and command interpretation arrangements. Keep each defined input, routing and state expectation. |
| T012 | `DUP-MDA-VALIDATION-PROJECTION-AND-SETTINGS-TEST-FIXTURES` | Share typed form, projection, settings and validator test data. Preserve authored values, required diagnostics and all original assertions. |

Duplicated lines fall from 14,836 of 220,388
(6.732%) to 14,267 of 220,189
(6.479%). Clone groups fall from 1,115 to 1,081.
The 28 inherited findings remain. The scan has zero new or worsened findings
and zero parse errors. All 130 previous affected declarations and
7,957 original discovered cases remain with six new middleware rows. All 8,028
executed affected tests pass with one existing skip. The two production scopes
cover all changed executable lines and all applicable changed branches.

### Ninety-fourth follow-up batch

The comparison base is `71aba85ffd317973b4ead75953c4968f39596aa5`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-RUNTIME-FORM-DIALOG-PRIVACY-AND-STATUS-TEST-FIXTURES` | Share reusable privacy and status arrangements. Keep microphone state, visibility, readback policy, output and assertions. |
| T012 | `DUP-DIALOGS-DATE-AND-SET-INPUT-WORKFLOW-TEST-FIXTURES` | Share test drivers and input arrangements. Keep each date and set case's original values, confidence, prompts and outcomes. |
| T012 | `DUP-GRPC-WIRE-AUDIO-AND-RECOGNITION-TEST-FIXTURES` | Share request, audio stream and recognition setup. Preserve the protocol, metadata, cancellation and asserted behavior. |
| T012 | `DUP-VOICE-APP-CAPTURE-AND-SPEECH-SURFACE-TEST-FIXTURES` | Share capture rendering, playback failure and form surface fixtures. Keep existing wake words, state, event order and output checks. |

Duplicated lines fall from 14,267 of 220,189
(6.479%) to 13,943 of 220,138
(6.334%). Clone groups fall from 1,081 to 1,056.
The 28 inherited findings remain. The scan has zero new or worsened findings
and zero parse errors. All 130 previous affected declarations and
7,606 original discovered cases remain. All 7,634 affected tests pass.

### Ninety-fifth follow-up batch

The comparison base is `3e2f7a3ed9e5a5f6684b9524b8b4a9d9e9b0ff8f`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-WAKE-MISS-AND-STITCHING-TEST-FIXTURES` | Share wake result and transcript stitching arrangements. Keep timing, text, retry and cancellation expectations. |
| T012 | `DUP-DIALOGS-SESSION-ENTRY-AND-FORM-PROMPT-TEST-FIXTURES` | Share session-entry and prompt setup. Preserve the wording, language, ordering and existing assertion criteria. |
| T012 | `DUP-SPEECH-STATE-MACHINE-AND-DIALOG-HOST-TEST-FIXTURES` | Share reducer and dialog-host flow arrangements. Keep each event, state and dispatch or cancellation outcome. |
| T012 | `DUP-BEHAVIOR-FORM-RULE-GUARDS-AND-CONTINUATIONS-TEST-FIXTURES` | Share form rule and continuation test inputs. Keep each rule, scope, field state, telemetry and assertion. |

Duplicated lines fall from 13,943 of 220,138
(6.334%) to 13,673 of 220,041
(6.214%). Clone groups fall from 1,056 to 1,038.
The 28 inherited findings remain. The scan has zero new or worsened findings
and zero parse errors. All 72 previous affected declarations and
7,335 original discovered cases remain. All 7,362 executed affected tests pass
with one existing skip.

### Ninety-sixth follow-up batch

The comparison base is `28626d229fd0e7d77a9557a60e4bf2eeeb7a741c`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-MICROPHONE-TRANSITION-AND-FIRST-PLAYBACK-TEST-FIXTURES` | Share microphone gate and playback setup. Preserve resource ownership, callbacks, deadlines and expected first-block outcomes. |
| T012 | `DUP-DIALOGS-CONFIRMATION-AND-CLOSING-REVIEW-TEST-FIXTURES` | Share confirmation, review and submission preparations. Keep original values and assertions. Both cancel-confirmation cases keep the same state transitions, safety-question match and telemetry. |
| T012 | `DUP-SPEECH-ASSISTANT-DIALOG-EFFECT-TEST-FIXTURES` | Share effect, queue, and confirmation command test arrangements. Preserve mode-specific context, errors and cancellation. |
| T012 | `DUP-TELEMETRY-ENVELOPE-AND-ADMISSION-TEST-FIXTURES` | Reuse specific telemetry session and payload arrangements. The existing outbox factory owns envelope construction with the same dependencies and preserves all payload observations. |

Duplicated lines fall from 13,673 of 220,041
(6.214%) to 13,378 of 219,818
(6.086%). Clone groups fall from 1,038 to 1,018.
The 28 inherited findings remain. The scan has zero new or worsened findings
and zero parse errors. All 131 previous affected declarations and
7,102 original discovered cases remain. All 7,130 affected tests pass.

### Ninety-seventh follow-up batch

The comparison base is `a3820b1e97a662a33ff6b28a56d3624fc18b9750`.

| Task | Finding IDs | Change and verification |
| --- | --- | --- |
| T012 | `DUP-SPELLING-DATE-AND-ALLOWED-VALUE-RUNTIME-TEST-FIXTURES` | Share runtime test arrangements for spelling, dates, and allowed values. Preserve each grammar, transcript, validation input, and assertion. |
| T012 | `DUP-DIALOG-TARGET-AND-FIELD-ARRANGEMENT-TEST-FIXTURES` | Share typed form target and field fixtures. Keep existing scenario data, identity, ordering and results. |
| T012 | `DUP-SHARED-CATALOG-INTENT-AND-SPEECH-TEST-ARRANGEMENTS` | Share catalog intent data and PCM test queue setup. Link the parser fixture into the three test assemblies that already have access to internal parser types. Keep the existing dependency graph, recording and transcript order, wake config, and individual assertions. |
| T012 | `DUP-MDA-SELECTION-AND-CATALOG-DRIFT-TEST-FIXTURES` | Share selection validation and catalog test preparations while retaining the original canonical cases and outcomes. |

Duplicated lines fall from 13,378 of 219,818
(6.086%) to 12,979 of 219,575
(5.911%). Clone groups fall from 1,018 to 963.
The 28 inherited findings remain. The scan has zero new or worsened findings
and zero parse errors. All 86 previous affected declarations and
8,207 original discovered cases remain. All 8,272 affected tests pass with one
existing skip.

### T012 acceptance evidence

Released Codemetr C# 0.4.1 measured all tracked C# files, including all test and
fixture sources, at the same minimum of 50 tokens. The full candidate contains
12,979 duplicated lines out of 219,575
eligible lines (5.9110%), satisfying the strict SC-006 limit.
Exact integration requires passing .NET, both Chromium checks, all Codacy checks,
unchanged production coverage, and equality of the integrated and qualified trees.
The remaining contract findings retain their separately assigned migration work.

### Main workflow settings fixture

T010 · `TEST-WORKFLOW-SETTINGS-COUPLING` · Alexander Bleissem. The published
Codemetr C# 0.5.0 check at `84bf71863dd932743b0900bb584c044646b7f9a2`
measured fixture coupling at 43 against the limit of 40. The settings runner
owns engaged host setup, dispatch and failure observation. Both facts retain
host disposal, strict mock setup and verification, and their original assertions.
Fixture coupling is 31 and runner coupling is 23. Both candidate settings facts,
all eight workflow cases and all 2,184 Speech Runtime tests passed. The separate
28 runtime contract findings retain their existing migration assignments.
[Settings tests](../../src/speech/Sprechen.Speech.Runtime.Tests/Dialogs/SpeechAssistant/SpeechAssistantWorkflowSettingsTests.cs)
· [Settings runner](../../src/speech/Sprechen.Speech.Runtime.Tests/Dialogs/SpeechAssistant/SpeechAssistantWorkflowSettingsRunner.cs)

### PCM onset observation ownership

T010 · `SOLID-S1-PCM-ONSET` · Alexander Bleissem. The segmenter chooses the
threshold where it already uses the capture policy and buffered audio. The peak
recorder stores the observation for capture diagnostics. Four characterization
cases passed with the previous and current ownership. They pin per-chunk peak,
frame count, estimated floor, threshold and onset across clean listening,
active playback, retry and recent playback. All 2,188 Speech Runtime tests
passed on each version with the characterization cases present.
[Segmenter](../../src/speech/Sprechen.Speech.App.CaptureRuntime/Services/PcmSpeechCaptureSegmenter.cs)
· [Peak recorder](../../src/speech/Sprechen.Speech.App.CaptureRuntime/Services/PcmSpeechCapturePeakLevel.cs)
· [Characterization cases](../../src/speech/Sprechen.Speech.Runtime.Tests/Services/PcmSpeechCaptureOnsetObservationsTests.cs)

### Bounded speech ring reads

T010 · `SOLID-L1-RING-READ` · Alexander Bleissem. The span-based capture path
previously worked with custom rings that implement the abstract `Read`.
Restore this at `ReadRightSized` with a bounded default copy. Preserve the
optimized in-memory override and explicit overrides. Validate actual capture
registration, backlog/live order, stale offsets, caller-owned bytes, checked
cursor movement, the existing partial-read allocation bound and scratch clearing.
[Public ring](../../src/speech/Sprechen.Speech.App.CaptureRuntime/Services/SpeechSampleRing.cs)
· [Registration](../../src/speech/Sprechen.Speech.App.CaptureRuntime/Extensions/SpeechCaptureRuntimeServiceCollectionExtensions.cs)
· [Contract tests](../../src/speech/Sprechen.Speech.Runtime.Tests/Services/SpeechSampleRingRightSizedReadTests.cs)

### Open batches

- T010 has 23 original runtime contract findings and T011 has five. All 28
  remain open in the [breaking runtime contract migration](../002-versioned-runtime-contracts/spec.md).
  Its [findings mapping](../002-versioned-runtime-contracts/findings.md) assigns
  every entry to a source-backed task, its owner and an acceptance check.
- T010 tracks `TEST-SESSION-ENTRY-WALL-CLOCK` under Alexander Bleissem. The
  scheduling probe reproduced the 500 ms guard failure with the original
  production code. The fake-clock prototype missed an injected raw 500 ms
  application delay. Keep the existing test while evaluating a timing seam
  that detects that delay and isolates unrelated scheduling. The same head
  passed attempt 2 of GitHub run 46466685683.
  The same threshold failed in the first attempt of GitHub run 46492341369
  at 723 ms for Spanish on `cf74ce3a7f273eae801851970821315becd482d5`.
  The timing test and the accepted-entry path had the same source. The five
  timing cases now run alone in CI and in a nonparallel xUnit collection. They
  retain the strict 500 ms assertion and failure-only phase diagnostics. All
  five rejected an injected 650 ms application delay. Holding the only
  ThreadPool worker for 650 ms also exceeded the deadline in all five cases,
  even in standalone processes. The cause of the earlier hosted failures
  remains open. If the isolated CI run exceeds the deadline, Alexander Bleissem
  will use its phase trace to locate the delay and compare it with runner
  scheduling before considering a production change.
